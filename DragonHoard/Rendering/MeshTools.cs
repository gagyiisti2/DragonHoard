using Silk.NET.Maths;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// Szamolasok egy mar beolvasott mesh-en: befoglalo doboz, kozepre tolas es atmeretezes.
    /// A betoltott modellek tetszoleges egysegben jonnek (a sarkany szarnyfesztavolsaga 153),
    /// ezert egysegesen atmeretezzuk oket.
    /// </summary>
    internal static class MeshTools
    {
        /// <summary>A csucsok tengelyekkel parhuzamos befoglalo doboza.</summary>
        public static (Vector3D<float> Min, Vector3D<float> Max) Bounds(MeshData mesh)
        {
            if (mesh.VertexCount == 0)
                throw new InvalidDataException("Mesh has no vertices");

            float[] v = mesh.Vertices;
            var min = new Vector3D<float>(float.MaxValue);
            var max = new Vector3D<float>(float.MinValue);

            for (int i = 0; i < v.Length; i += MeshData.FloatsPerVertex)
            {
                var position = new Vector3D<float>(v[i], v[i + 1], v[i + 2]);
                min = Vector3D.Min(min, position);
                max = Vector3D.Max(max, position);
            }

            return (min, max);
        }

        /// <summary>
        /// Uj mesh: a doboz kozepe az origoba kerul, es a legnagyobb kiterjedes targetSize lesz.
        /// Egyenletes skalazas, ezert a normal es az uv valtozatlan.
        /// </summary>
        public static MeshData Normalize(MeshData mesh, float targetSize)
        {
            var (min, max) = Bounds(mesh);

            Vector3D<float> size = max - min;
            float largest = MathF.Max(size.X, MathF.Max(size.Y, size.Z));
            if (largest <= 0f)
                throw new InvalidDataException("Mesh has zero size");

            Vector3D<float> center = (min + max) * 0.5f;
            float scale = targetSize / largest;

            // masolaton dolgozunk: a bemeneti mesh nem valtozik
            float[] vertices = (float[])mesh.Vertices.Clone();
            for (int i = 0; i < vertices.Length; i += MeshData.FloatsPerVertex)
            {
                vertices[i] = (vertices[i] - center.X) * scale;
                vertices[i + 1] = (vertices[i + 1] - center.Y) * scale;
                vertices[i + 2] = (vertices[i + 2] - center.Z) * scale;
            }

            return new MeshData(vertices, (uint[])mesh.Indices.Clone());
        }
    }
}
