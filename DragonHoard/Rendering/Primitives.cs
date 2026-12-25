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

        /// <summary>
        /// Uv-gomb az origo korul (a varratnal duplikalt csuccsal): (slices+1)*(stacks+1) csucs,
        /// slices*stacks*6 index (a polusoknal elfajult haromszogekkel). Normal = pozicio / sugar,
        /// uv = (j/slices, i/stacks), v = 0 az eszaki polus (+Y).
        /// </summary>
        public static MeshData Sphere(float radius, int slices, int stacks)
        {
            var vertices = new List<float>((slices + 1) * (stacks + 1) * MeshData.FloatsPerVertex);
            var indices = new List<uint>(slices * stacks * 6);

            // gyuruk felulrol lefele: phi = 0 az eszaki, phi = pi a deli polus
            for(int i = 0; i <= stacks; i++)
            {
                float phi = MathF.PI * i / stacks;
                float y = MathF.Cos(phi);
                float ringRadius = MathF.Sin(phi);

                for (int j = 0; j <= slices; j++)
                {
                    float theta = 2f * MathF.PI * j / slices;
                    var normal = new Vector3D<float>(ringRadius * MathF.Sin(theta), y, ringRadius * MathF.Cos(theta));
                    AddVertex(vertices, normal * radius, normal, (float)j / slices, (float)i / stacks);
                }
            }

            uint rowLength = (uint)(slices + 1);
            for (int i = 0; i < stacks; i++)
            {
                for (int j = 0; j < slices; j++)
                {
                    // kivulrol nezve: bal felso, bal also, jobb also, jobb felso
                    uint topLeft = (uint)i * rowLength + (uint)j;
                    uint topRight = topLeft + 1;
                    uint bottomLeft = topLeft + rowLength;
                    uint bottomRight = bottomLeft + 1;

                    indices.AddRange([topLeft, bottomLeft, bottomRight, topLeft, bottomRight, topRight]);
                }
            }

            return new MeshData(vertices.ToArray(), indices.ToArray());
        }

        /// <summary>
        /// Zart henger, tengelye az Y, y = -height/2 .. +height/2: palast (vizszintes normalokkal)
        /// es ket fedolap (kozeppont + perem, normal +-Y).
        /// </summary>
        public static MeshData Cylinder(float radius, float height, int segments)
        {
            var vertices = new List<float>((4 * segments + 6) * MeshData.FloatsPerVertex);
            var indices = new List<uint>(12 * segments);

            float halfHeight = height * 0.5f;
            
            for (int j = 0; j <= segments; j++)
            {
                float theta = 2f * MathF.PI * j / segments;
                var normal = new Vector3D<float>(MathF.Sin(theta), 0f, MathF.Cos(theta));
                float u = (float)j / segments;

                AddVertex(vertices, normal * radius + new Vector3D<float>(0f, -halfHeight, 0f), normal, u, 1f); // also
                AddVertex(vertices, normal * radius + new Vector3D<float>(0f, halfHeight, 0f), normal, u, 0f);  // felso
            }
            AddSideIndices(indices, segments);

            AddCap(vertices, indices, radius, halfHeight, segments, facingUp: true, uvRepeat: 1f);
            AddCap(vertices, indices, radius, -halfHeight, segments, facingUp: false, uvRepeat: 1f);


            return new MeshData(vertices.ToArray(), indices.ToArray());
        }

        /// <summary>
        /// Nyitott csonkakup (csak palast): alja y = 0 (bottomRadius), teteje y = height (topRadius).
        /// A normal a ferde feluletre meroleges, kifele mutat. uv: u = szog/2pi * uvRepeat, v = magassag/height * uvRepeat.
        /// </summary>
        public static MeshData Frustum(float bottomRadius, float topRadius, float height, int segments, float uvRepeat)
        {
            var vertices = new List<float>(2 * (segments + 1) * MeshData.FloatsPerVertex);
            var indices = new List<uint>(6 * segments);

            // a palast oldalt nezve az (rb, 0) -> (rt, h) szakasz; a ra meroleges, kifele mutato irany
            // (h, rb - rt), vagyis vizszintesen 1, felfele (rb - rt) / h aranyban
            float slope = (bottomRadius - topRadius) / height;

            for (int j = 0; j <= segments; j++)
            {
                float theta = 2f * MathF.PI * j / segments;
                var direction = new Vector3D<float>(MathF.Sin(theta), 0f, MathF.Cos(theta));
                var normal = Vector3D.Normalize(new Vector3D<float>(direction.X, slope, direction.Z));
                float u = (float)j / segments * uvRepeat;

                AddVertex(vertices, direction * bottomRadius, normal, u, uvRepeat);                                 // also
                AddVertex(vertices, direction * topRadius + new Vector3D<float>(0f, height, 0f), normal, u, 0f);    // felso
            }
            AddSideIndices(indices, segments);

            return new MeshData(vertices.ToArray(), indices.ToArray());
        }

        /// <summary>
        /// Vizszintes korong az y = 0 sikban, normal +Y, felulrol nezve CCW: kozeppont + segments+1 peremcsucs.
        /// Sikvetitett uv: (x/r*0.5+0.5)*uvRepeat, (z/r*0.5+0.5)*uvRepeat.
        /// </summary>
        public static MeshData Disk(float radius, int segments, float uvRepeat)
        {
            var vertices = new List<float>((segments + 2) * MeshData.FloatsPerVertex);
            var indices = new List<uint>(3 * segments);

            AddCap(vertices, indices, radius, 0f, segments, facingUp: true, uvRepeat);

            return new MeshData(vertices.ToArray(), indices.ToArray());
        }

        /// <summary>
        /// Palast-indexek a henger es a csonkakup kozos csucssorrendjehez: szogenkent (also, felso) par,
        /// kivulrol nezve a kovetkezo par jobbra van.
        /// </summary>
        private static void AddSideIndices(List<uint> indices, int segments)
        {
            for (int j = 0; j < segments; j++)
            {
                uint bottom = (uint)(2 * j);
                uint top = bottom + 1;
                uint nextBottom = bottom + 2;
                uint nextTop = bottom + 3;

                // bal felso, bal also, jobb also | bal felso, jobb also, jobb felso
                indices.AddRange([top, bottom, nextBottom, top, nextBottom, nextTop]);
            }
        }

        /// <summary>
        /// Kor alaku lap az adott magassagban: kozeppont + segments+1 peremcsucs (legyezo).
        /// facingUp: felulrol nezve CCW, normal +Y; kulonben alulrol nezve CCW, normal -Y.
        /// </summary>
        private static void AddCap(List<float> vertices, List<uint> indices, float radius, float y,
            int segments, bool facingUp, float uvRepeat)
        {
            uint center = (uint)(vertices.Count / MeshData.FloatsPerVertex);
            var normal = new Vector3D<float>(0f, facingUp ? 1f : -1f, 0f);

            AddVertex(vertices, new Vector3D<float>(0f, y, 0f), normal, 0.5f * uvRepeat, 0.5f * uvRepeat);
            for (int j = 0; j <= segments; j++)
            {
                float theta = 2f * MathF.PI * j / segments;
                float x = MathF.Sin(theta);
                float z = MathF.Cos(theta);
                AddVertex(vertices, new Vector3D<float>(x * radius, y, z * radius), normal,
                    (x * 0.5f + 0.5f) * uvRepeat, (z * 0.5f + 0.5f) * uvRepeat);
            }

            for (int j = 0; j < segments; j++)
            {
                uint current = center + 1 + (uint)j;
                uint next = current + 1;

                // felulrol nezve a novekvo szog CCW, ezert a felso lapnal (kozep, aktualis, kovetkezo),
                // az alsonal forditva, hogy alulrol nezve legyen CCW
                if (facingUp)
                    indices.AddRange([center, current, next]);
                else
                    indices.AddRange([center, next, current]);
            }
        }

        /// <summary>
        /// Egysegnegyzet az XY sikban ([-0.5, 0.5]), normal +Z, a +Z felol nezve CCW. A sprite-ok (billboard)
        /// alapja: a sprite.vert a kamera fele forditja. uv mint a kocka lapjain: bal also (0,1), jobb felso (1,0).
        /// </summary>
        public static MeshData Quad()
        {
            var vertices = new List<float>(4 * MeshData.FloatsPerVertex);
            var normal = new Vector3D<float>(0f, 0f, 1f);

            AddVertex(vertices, new Vector3D<float>(-0.5f, -0.5f, 0f), normal, 0f, 1f); // bal also
            AddVertex(vertices, new Vector3D<float>(0.5f, -0.5f, 0f), normal, 1f, 1f);  // jobb also
            AddVertex(vertices, new Vector3D<float>(0.5f, 0.5f, 0f), normal, 1f, 0f);   // jobb felso
            AddVertex(vertices, new Vector3D<float>(-0.5f, 0.5f, 0f), normal, 0f, 0f);  // bal felso

            uint[] indices = { 0, 1, 2, 0, 2, 3 };

            return new MeshData(vertices.ToArray(), indices);
        }
    }
}
