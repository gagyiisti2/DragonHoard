using System.Globalization;
using System.Xml;
using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Assets
{
    /// <summary>
    /// COLLADA (.dae) olvaso: a jelenet osszes haromszoget egyetlen MeshData-ba gyujti
    /// (pozicio, normal, uv). Kezeli az instance_geometry-t es az instance_controller-t (skin,
    /// alappozban), a csomopontok transzformacioit, a valasztott uv-keszletet es a Z_UP -> Y_UP valtast.
    ///
    /// Matrixok: a COLLADA oszlopvektoros, a Silk.NET sorvektoros, ezert a beolvasott matrixokat
    /// transzponaljuk, es a szorzasi sorrend megfordul (a pontra elobb hato matrix all balra).
    /// </summary>
    internal static class ColladaReader
    {
        private const string Namespace = "http://www.collada.org/2005/11/COLLADASchema";

        public static MeshData Read(string xml, int texcoordSet = 0)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);

            var reader = new SceneReader(document, texcoordSet);
            return reader.ReadScene();
        }

        /// <summary>Egy beolvasas allapota: a dokumentum es a gyujtott csucsok/indexek.</summary>
        private sealed class SceneReader
        {
            private readonly XmlDocument document;
            private readonly XmlNamespaceManager ns;
            private readonly int texcoordSet;
            private readonly bool zUp;

            private readonly List<float> vertices = new();
            private readonly List<uint> indices = new();

            public SceneReader(XmlDocument document, int texcoordSet)
            {
                this.document = document;
                this.texcoordSet = texcoordSet;

                ns = new XmlNamespaceManager(document.NameTable);
                ns.AddNamespace("c", Namespace);

                // ha nincs megadva, a COLLADA alapertelmezese az Y_UP
                string upAxis = document.SelectSingleNode("/c:COLLADA/c:asset/c:up_axis", ns)?.InnerText.Trim() ?? "Y_UP";
                zUp = upAxis == "Z_UP";
            }

            public MeshData ReadScene()
            {
                XmlElement scene = FindVisualScene();
                VisitChildren(scene, Matrix4X4<float>.Identity);

                if (indices.Count == 0)
                    throw new InvalidDataException("No triangle geometry found in the COLLADA scene");

                return new MeshData(vertices.ToArray(), indices.ToArray());
            }

            private XmlElement FindVisualScene()
            {
                string? url = (document.SelectSingleNode("/c:COLLADA/c:scene/c:instance_visual_scene", ns) as XmlElement)
                    ?.GetAttribute("url");

                if (!string.IsNullOrEmpty(url))
                    return FindById("visual_scene", url);

                return document.SelectSingleNode("//c:visual_scene", ns) as XmlElement
                    ?? throw new InvalidDataException("No visual_scene found in the COLLADA file");
            }

            /// <summary>Egy csomopont (vagy a visual_scene) gyerek-node-jainak bejarasa.</summary>
            private void VisitChildren(XmlElement parent, Matrix4X4<float> parentWorld)
            {
                foreach (XmlElement child in ChildElements(parent))
                {
                    if (child.LocalName == "node")
                        VisitNode(child, parentWorld);
                }
            }

            private void VisitNode(XmlElement node, Matrix4X4<float> parentWorld)
            {
                // a transzformalo elemek dokumentum-sorrendben E1..En; sorvektorosan Local = En * ... * E1,
                // vagyis a pontra az utolso elem hat eloszor (mint a COLLADA-ban)
                Matrix4X4<float> local = Matrix4X4<float>.Identity;
                foreach (XmlElement child in ChildElements(node))
                {
                    Matrix4X4<float>? element = ReadTransformElement(child);
                    if (element.HasValue)
                        local = element.Value * local;
                }

                Matrix4X4<float> world = local * parentWorld;

                foreach (XmlElement child in ChildElements(node))
                {
                    switch (child.LocalName)
                    {
                        case "instance_geometry":
                            AddGeometry(FindById("geometry", child.GetAttribute("url")), world);
                            break;

                        case "instance_controller":
                            AddController(FindById("controller", child.GetAttribute("url")), world);
                            break;

                        case "node":
                            VisitNode(child, world);
                            break;
                    }
                }
            }

            private static Matrix4X4<float>? ReadTransformElement(XmlElement element)
            {
                switch (element.LocalName)
                {
                    case "translate":
                    {
                        float[] v = ParseFloats(element.InnerText);
                        return Matrix4X4.CreateTranslation(new Vector3D<float>(v[0], v[1], v[2]));
                    }
                    case "scale":
                    {
                        float[] v = ParseFloats(element.InnerText);
                        return Matrix4X4.CreateScale(new Vector3D<float>(v[0], v[1], v[2]));
                    }
                    case "rotate":
                    {
                        // tengely (x y z) es szog fokban
                        float[] v = ParseFloats(element.InnerText);
                        var axis = new Vector3D<float>(v[0], v[1], v[2]);
                        if (axis.Length == 0f || v[3] == 0f)
                            return Matrix4X4<float>.Identity;
                        return Matrix4X4.CreateFromAxisAngle(Vector3D.Normalize(axis), v[3] * MathF.PI / 180f);
                    }
                    case "matrix":
                        return ParseColladaMatrix(element.InnerText);

                    default:
                        return null;
                }
            }

            /// <summary>
            /// Skinnelt mesh alappozban: a skin forras-geometriaja, a bind_shape_matrix-szal.
            /// A csontokat es az animaciokat nem hasznaljuk.
            /// </summary>
            private void AddController(XmlElement controller, Matrix4X4<float> world)
            {
                XmlElement skin = controller.SelectSingleNode("c:skin", ns) as XmlElement
                    ?? throw new InvalidDataException($"Controller '{controller.GetAttribute("id")}' has no skin");

                Matrix4X4<float> bindShape = Matrix4X4<float>.Identity;
                if (skin.SelectSingleNode("c:bind_shape_matrix", ns) is XmlElement bindShapeElement)
                    bindShape = ParseColladaMatrix(bindShapeElement.InnerText);

                // a pontra elobb a bind shape hat, utana a csomopont: sorvektorosan BindShape * World
                AddGeometry(FindById("geometry", skin.GetAttribute("source")), bindShape * world);
            }

            private void AddGeometry(XmlElement geometry, Matrix4X4<float> transform)
            {
                // pl. spline-geometria: nincs benne haromszog
                if (geometry.SelectSingleNode("c:mesh", ns) is not XmlElement mesh)
                    return;

                Matrix3X3<float> normalMatrix = Transforms.NormalMatrix(transform);
                var sourceCache = new Dictionary<string, Source>();

                foreach (XmlElement primitive in ChildElements(mesh))
                {
                    if (primitive.LocalName is "triangles" or "polylist")
                        AddPrimitive(geometry, mesh, primitive, transform, normalMatrix, sourceCache);
                }
            }

            private void AddPrimitive(XmlElement geometry, XmlElement mesh, XmlElement primitive,
                Matrix4X4<float> transform, Matrix3X3<float> normalMatrix, Dictionary<string, Source> sourceCache)
            {
                var inputs = primitive.SelectNodes("c:input", ns)!.Cast<XmlElement>().ToList();
                if (inputs.Count == 0)
                    return;

                int stride = inputs.Max(i => int.Parse(i.GetAttribute("offset"), CultureInfo.InvariantCulture)) + 1;

                XmlElement vertexInput = inputs.FirstOrDefault(i => i.GetAttribute("semantic") == "VERTEX")
                    ?? throw new InvalidDataException($"Geometry '{geometry.GetAttribute("id")}' has a primitive without VERTEX input");
                XmlElement? normalInput = inputs.FirstOrDefault(i => i.GetAttribute("semantic") == "NORMAL");
                XmlElement? uvInput = SelectTexcoordInput(geometry, inputs);

                // a VERTEX a <vertices> elemre mutat, annak a POSITION bemenete a valodi forras
                XmlElement verticesElement = FindInMesh(mesh, "vertices", vertexInput.GetAttribute("source"));
                XmlElement positionInput = verticesElement.SelectSingleNode("c:input[@semantic='POSITION']", ns) as XmlElement
                    ?? throw new InvalidDataException($"Vertices '{verticesElement.GetAttribute("id")}' has no POSITION input");

                Source positions = GetSource(mesh, positionInput.GetAttribute("source"), 3, sourceCache);
                Source? normals = normalInput is null ? null : GetSource(mesh, normalInput.GetAttribute("source"), 3, sourceCache);
                Source? uvs = uvInput is null ? null : GetSource(mesh, uvInput.GetAttribute("source"), 2, sourceCache);

                int vertexOffset = Offset(vertexInput);
                int normalOffset = normalInput is null ? -1 : Offset(normalInput);
                int uvOffset = uvInput is null ? -1 : Offset(uvInput);

                int[] p = ParseInts(primitive.SelectSingleNode("c:p", ns)?.InnerText ?? "");
                int cornerCount = p.Length / stride;

                // sokszogenkenti csucsszam: polylistnel a vcount, haromszogeknel mindig 3
                int[] polygonSizes = primitive.LocalName == "polylist"
                    ? ParseInts(primitive.SelectSingleNode("c:vcount", ns)?.InnerText ?? "")
                    : Enumerable.Repeat(3, cornerCount / 3).ToArray();

                // azonos sarkok (pozicio, normal, uv index) egyetlen csucsot kapnak
                var cornerToVertex = new Dictionary<(int Position, int Normal, int Uv), uint>();

                uint CornerVertex(int corner)
                {
                    int baseIndex = corner * stride;
                    int positionIndex = p[baseIndex + vertexOffset];
                    int normalIndex = normalOffset >= 0 ? p[baseIndex + normalOffset] : -1;
                    int uvIndex = uvOffset >= 0 ? p[baseIndex + uvOffset] : -1;

                    var key = (positionIndex, normalIndex, uvIndex);
                    if (!cornerToVertex.TryGetValue(key, out uint vertex))
                    {
                        vertex = EmitVertex(positions, positionIndex, normals, normalIndex, uvs, uvIndex, transform, normalMatrix);
                        cornerToVertex.Add(key, vertex);
                    }
                    return vertex;
                }

                int firstCorner = 0;
                foreach (int size in polygonSizes)
                {
                    if (firstCorner + size > cornerCount)
                        throw new InvalidDataException($"Geometry '{geometry.GetAttribute("id")}': the <p> list is shorter than the polygon counts");

                    // legyezo-haromszogeles: (0, i, i + 1)
                    for (int i = 1; i + 1 < size; i++)
                    {
                        indices.Add(CornerVertex(firstCorner));
                        indices.Add(CornerVertex(firstCorner + i));
                        indices.Add(CornerVertex(firstCorner + i + 1));
                    }
                    firstCorner += size;
                }
            }

            /// <summary>
            /// A kert uv-keszlet bemenete. Ha a primitivnek nincs TEXCOORD bemenete, null (uv = 0, 0);
            /// ha van, de a kert keszlet nincs koztuk, az hiba (kulonben csendben rossz lenne a textura).
            /// </summary>
            private XmlElement? SelectTexcoordInput(XmlElement geometry, List<XmlElement> inputs)
            {
                var texcoords = inputs.Where(i => i.GetAttribute("semantic") == "TEXCOORD").ToList();
                if (texcoords.Count == 0)
                    return null;

                foreach (XmlElement input in texcoords)
                {
                    string set = input.GetAttribute("set");
                    int setNumber = set.Length == 0 ? 0 : int.Parse(set, CultureInfo.InvariantCulture);
                    if (setNumber == texcoordSet)
                        return input;
                }

                throw new InvalidDataException(
                    $"TEXCOORD set {texcoordSet} not found in geometry '{geometry.GetAttribute("id")}'");
            }

            private uint EmitVertex(Source positions, int positionIndex, Source? normals, int normalIndex,
                Source? uvs, int uvIndex, Matrix4X4<float> transform, Matrix3X3<float> normalMatrix)
            {
                Vector3D<float> position = TransformPoint(positions.Vector3(positionIndex), transform);

                Vector3D<float> normal = normals is null
                    ? Vector3D<float>.UnitY
                    : TransformNormal(normals.Vector3(normalIndex), normalMatrix);
                if (normal.Length > 0f)
                    normal = Vector3D.Normalize(normal);

                if (zUp)
                {
                    // (x, y, z) -> (x, z, -y): forgatas az X tengely korul, a korbejaras megmarad
                    position = new Vector3D<float>(position.X, position.Z, -position.Y);
                    normal = new Vector3D<float>(normal.X, normal.Z, -normal.Y);
                }

                float u = 0f, v = 0f;
                if (uvs is not null)
                {
                    u = uvs.Get(uvIndex, 0);
                    // a COLLADA-ban v = 0 a kep alja, nalunk a teteje (tukrozes nelkul toltott textura)
                    v = 1f - uvs.Get(uvIndex, 1);
                }

                uint vertexIndex = (uint)(vertices.Count / MeshData.FloatsPerVertex);
                vertices.Add(position.X);
                vertices.Add(position.Y);
                vertices.Add(position.Z);
                vertices.Add(normal.X);
                vertices.Add(normal.Y);
                vertices.Add(normal.Z);
                vertices.Add(u);
                vertices.Add(v);
                return vertexIndex;
            }

            private Source GetSource(XmlElement mesh, string url, int defaultStride, Dictionary<string, Source> cache)
            {
                if (cache.TryGetValue(url, out Source? cached))
                    return cached;

                XmlElement sourceElement = FindInMesh(mesh, "source", url);
                float[] data = ParseFloats(sourceElement.SelectSingleNode("c:float_array", ns)?.InnerText ?? "");

                string strideText = (sourceElement.SelectSingleNode("c:technique_common/c:accessor", ns) as XmlElement)
                    ?.GetAttribute("stride") ?? "";
                int stride = strideText.Length == 0 ? defaultStride : int.Parse(strideText, CultureInfo.InvariantCulture);

                var source = new Source(data, stride);
                cache.Add(url, source);
                return source;
            }

            private XmlElement FindInMesh(XmlElement mesh, string elementName, string url)
            {
                string id = url.TrimStart('#');
                return mesh.SelectSingleNode($"c:{elementName}[@id='{id}']", ns) as XmlElement
                    ?? throw new InvalidDataException($"COLLADA reference '{url}' ({elementName}) not found");
            }

            private XmlElement FindById(string elementName, string url)
            {
                string id = url.TrimStart('#');
                return document.SelectSingleNode($"//c:{elementName}[@id='{id}']", ns) as XmlElement
                    ?? throw new InvalidDataException($"COLLADA reference '{url}' ({elementName}) not found");
            }

            private static IEnumerable<XmlElement> ChildElements(XmlElement parent) =>
                parent.ChildNodes.OfType<XmlElement>().Where(e => e.NamespaceURI == Namespace);

            private static int Offset(XmlElement input) =>
                int.Parse(input.GetAttribute("offset"), CultureInfo.InvariantCulture);
        }

        /// <summary>Egy float_array a lepeskozevel (stride): az i-edik elem a [i * Stride ...] helyen kezdodik.</summary>
        private sealed record Source(float[] Data, int Stride)
        {
            public float Get(int index, int component)
            {
                int at = index * Stride + component;
                if (index < 0 || at >= Data.Length)
                    throw new InvalidDataException($"COLLADA index {index} is out of range");
                return Data[at];
            }

            public Vector3D<float> Vector3(int index) => new(Get(index, 0), Get(index, 1), Get(index, 2));
        }

        /// <summary>Pont transzformacioja sorvektorosan: p * M (az eltolassal egyutt).</summary>
        private static Vector3D<float> TransformPoint(Vector3D<float> p, Matrix4X4<float> m) => new(
            p.X * m.M11 + p.Y * m.M21 + p.Z * m.M31 + m.M41,
            p.X * m.M12 + p.Y * m.M22 + p.Z * m.M32 + m.M42,
            p.X * m.M13 + p.Y * m.M23 + p.Z * m.M33 + m.M43);

        /// <summary>Normal transzformacioja sorvektorosan: n * N (a normalmatrix-szal).</summary>
        private static Vector3D<float> TransformNormal(Vector3D<float> n, Matrix3X3<float> m) => new(
            n.X * m.M11 + n.Y * m.M21 + n.Z * m.M31,
            n.X * m.M12 + n.Y * m.M22 + n.Z * m.M32,
            n.X * m.M13 + n.Y * m.M23 + n.Z * m.M33);

        /// <summary>A COLLADA 16 szamos matrixa (soronkent irva, oszlopvektoros) sorvektoros alakban.</summary>
        private static Matrix4X4<float> ParseColladaMatrix(string text)
        {
            float[] v = ParseFloats(text);
            if (v.Length != 16)
                throw new InvalidDataException($"A COLLADA matrix needs 16 numbers, found {v.Length}");

            var columnMajor = new Matrix4X4<float>(
                v[0], v[1], v[2], v[3],
                v[4], v[5], v[6], v[7],
                v[8], v[9], v[10], v[11],
                v[12], v[13], v[14], v[15]);
            return Matrix4X4.Transpose(columnMajor);
        }

        private static readonly char[] Whitespace = { ' ', '\n', '\r', '\t' };

        private static float[] ParseFloats(string text) =>
            text.Split(Whitespace, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => float.Parse(s, CultureInfo.InvariantCulture))
                .ToArray();

        private static int[] ParseInts(string text) =>
            text.Split(Whitespace, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                .ToArray();
    }
}
