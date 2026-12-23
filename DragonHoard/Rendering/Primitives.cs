using Silk.NET.Maths;

namespace DragonHoard.Rendering
{
    internal static class Primitives
    {
        /// <summary>
        /// Egysegkocka a [-0.5, 0.5] tartomanyban. Laponkent 4 csucs (sajat normallal es uv-val),
        /// kivulrol nezve az oramutatoval ellentetes (CCW) haromszogekkel.
        /// </summary>
        public static MeshData Cube()
        {
            var vertices = new List<float>(24 * MeshData.FloatsPerVertex);
            var indices = new List<uint>(36);

            // minden laphoz: normal, "jobbra" es "felfele" irany a lapon belul (jobbra x felfele = normal)
            AddFace(vertices, indices, new(0, 0, 1), new(1, 0, 0), new(0, 1, 0));    // elol   (+Z)
            AddFace(vertices, indices, new(0, 0, -1), new(-1, 0, 0), new(0, 1, 0));   // hatul  (-Z)
            AddFace(vertices, indices, new(1, 0, 0), new(0, 0, -1), new(0, 1, 0));    // jobbra (+X)
            AddFace(vertices, indices, new(-1, 0, 0), new(0, 0, 1), new(0, 1, 0));    // balra  (-X)
            AddFace(vertices, indices, new(0, 1, 0), new(1, 0, 0), new(0, 0, -1));    // fent   (+Y)
            AddFace(vertices, indices, new(0, -1, 0), new(1, 0, 0), new(0, 0, 1));    // lent   (-Y)

            return new MeshData(vertices.ToArray(), indices.ToArray());
        }

        private static void AddFace(List<float> vertices, List<uint> indices,
            Vector3D<float> normal, Vector3D<float> right, Vector3D<float> up)
        {
            uint first = (uint)(vertices.Count / MeshData.FloatsPerVertex);

            Vector3D<float> center = normal * 0.5f;
            Vector3D<float> r = right * 0.5f;
            Vector3D<float> u = up * 0.5f;

            // v = 0 a kep teteje (a texturakat tukrozes nelkul toltjuk be)
            AddVertex(vertices, center - r - u, normal, 0f, 1f); // bal also
            AddVertex(vertices, center + r - u, normal, 1f, 1f); // jobb also
            AddVertex(vertices, center + r + u, normal, 1f, 0f); // jobb felso
            AddVertex(vertices, center - r + u, normal, 0f, 0f); // bal felso

            // bal also -> jobb also -> jobb felso, es bal also -> jobb felso -> bal felso: mindketto CCW
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }

        private static void AddVertex(List<float> verticies, Vector3D<float> position, Vector3D<float> normal, float u, float v)
        {
            verticies.AddRange([position.X, position.Y, position.Z, normal.X, normal.Y, normal.Z, u, v]);
        }

        /// <summary>
        /// Vizszintes negyzet alaku lap az y = 0 sikban, a [-size/2, size/2] tartomanyban (x es z).
        /// A normal felfele mutat, felulrol nezve CCW. Az uv 0..uvRepeat, igy egy Repeat-es
        /// textura uvRepeat-szer ismetlodik a lapon.
        /// </summary>
        public static MeshData Plane(float size, float uvRepeat)
        {
            var vertices = new List<float>(4 * MeshData.FloatsPerVertex);

            float h = size * 0.5f;
            var normal = new Vector3D<float>(0f, 1f, 0f);

            // mint a kocka teteje: felulrol nezve "jobbra" a +X, "fel" a -Z
            AddVertex(vertices, new Vector3D<float>(-h, 0f, h), normal, 0f, uvRepeat);       // bal also
            AddVertex(vertices, new Vector3D<float>(h, 0f, h), normal, uvRepeat, uvRepeat);  // jobb also
            AddVertex(vertices, new Vector3D<float>(h, 0f, -h), normal, uvRepeat, 0f);       // jobb felso
            AddVertex(vertices, new Vector3D<float>(-h, 0f, -h), normal, 0f, 0f);            // bal felso

            uint[] indices = { 0, 1, 2, 0, 2, 3 };

            return new MeshData(vertices.ToArray(), indices);
        }
    }
}
