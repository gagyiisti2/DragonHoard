using Silk.NET.Maths;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// A skybox kockaja a [-1, 1] tartomanyban, egy 4x3-as "kereszt" elrendezesu kephez.
    /// A kockat belulrol latjuk, ezert a haromszogek belulrol nezve CCW-k.
    /// A tablazat a szeminariumi GlObject.CreateSkyBox-bol szarmazik (pozicio x2).
    /// </summary>
    internal static class SkyboxGeometry
    {
        private const int Columns = 4;
        private const int Rows = 3;

        // laponkent 4 csucs: fent, elol (+Z), balra (-X), lent, hatul (-Z), jobbra (+X)
        private static readonly Vector3D<float>[] Positions =
        [
            new(-1, 1, 1), new(1, 1, 1), new(1, 1, -1), new(-1, 1, -1),        // fent
            new(-1, 1, 1), new(-1, -1, 1), new(1, -1, 1), new(1, 1, 1),        // elol (+Z)
            new(-1, 1, 1), new(-1, 1, -1), new(-1, -1, -1), new(-1, -1, 1),    // balra (-X)
            new(-1, -1, 1), new(1, -1, 1), new(1, -1, -1), new(-1, -1, -1),    // lent
            new(1, 1, -1), new(-1, 1, -1), new(-1, -1, -1), new(1, -1, -1),    // hatul (-Z)
            new(1, 1, 1), new(1, 1, -1), new(1, -1, -1), new(1, -1, 1),        // jobbra (+X)
        ];

        // a csucsok helye a kepen, RACSEGYSEGBEN (u * 4, v * 3): igy jol olvashato, melyik cella
        private static readonly Vector2D<float>[] GridUvs =
        [
            new(1, 0), new(2, 0), new(2, 1), new(1, 1),
            new(4, 1), new(4, 2), new(3, 2), new(3, 1),
            new(0, 1), new(1, 1), new(1, 2), new(0, 2),
            new(1, 3), new(2, 3), new(2, 2), new(1, 2),
            new(2, 1), new(1, 1), new(1, 2), new(2, 2),
            new(3, 1), new(2, 1), new(2, 2), new(3, 2),
        ];

        // befele mutato normalok (a skybox-shader nem hasznalja, csak a kozos csucsformatum miatt kell)
        private static readonly Vector3D<float>[] FaceNormals =
        [
            new(0, -1, 0), new(0, 0, -1), new(1, 0, 0), new(0, 1, 0), new(0, 0, 1), new(-1, 0, 0),
        ];

        private static readonly uint[] Indices =
        [
            0, 2, 1, 0, 3, 2,
            4, 6, 5, 4, 7, 6,
            8, 10, 9, 10, 8, 11,
            12, 13, 14, 12, 14, 15,
            17, 19, 16, 17, 18, 19,
            20, 21, 22, 20, 22, 23,
        ];

        public static MeshData Create(int textureWidth, int textureHeight)
        {
            // fel texelnyi behuzas a cellak szeleitol: igy linearis szuresnel nem szivarog be a szomszed cella (varrat)
            float insetU = 0.5f / textureWidth;
            float insetV = 0.5f / textureHeight;

            var vertices = new List<float>(Positions.Length * MeshData.FloatsPerVertex);

            for (int face = 0; face < FaceNormals.Length; face++)
            {
                int first = face * 4;

                // a lap cellaja: a 4 sarok racskoordinatainak minimuma
                float column = MathF.Min(MathF.Min(GridUvs[first].X, GridUvs[first + 1].X), MathF.Min(GridUvs[first + 2].X, GridUvs[first + 3].X));
                float row = MathF.Min(MathF.Min(GridUvs[first].Y, GridUvs[first + 1].Y), MathF.Min(GridUvs[first + 2].Y, GridUvs[first + 3].Y));

                for (int i = first; i < first + 4; i++)
                {
                    float u = Math.Clamp(GridUvs[i].X / Columns, column / Columns + insetU, (column + 1) / Columns - insetU);
                    float v = Math.Clamp(GridUvs[i].Y / Rows, row / Rows + insetV, (row + 1) / Rows - insetV);

                    Vector3D<float> p = Positions[i];
                    Vector3D<float> n = FaceNormals[face];
                    vertices.AddRange([p.X, p.Y, p.Z, n.X, n.Y, n.Z, u, v]);
                }
            }

            return new MeshData(vertices.ToArray(), (uint[])Indices.Clone());
        }
    }
}
