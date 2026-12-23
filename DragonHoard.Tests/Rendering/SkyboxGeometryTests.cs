using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class SkyboxGeometryTests
    {
        private const int Width = 1024;
        private const int Height = 768;

        [Fact]
        public void Skybox_Has24VerticesAnd36Indices()
        {
            MeshData skybox = SkyboxGeometry.Create(Width, Height);

            Assert.Equal(24, skybox.VertexCount);
            Assert.Equal(36, skybox.Indices.Length);
        }

        [Fact]
        public void Skybox_TrianglesFaceInward()
        {
            MeshData skybox = SkyboxGeometry.Create(Width, Height);
            Assert.NotEmpty(skybox.Indices);

            for (int t = 0; t < skybox.Indices.Length; t += 3)
            {
                Vector3D<float> a = Position(skybox, (int)skybox.Indices[t]);
                Vector3D<float> b = Position(skybox, (int)skybox.Indices[t + 1]);
                Vector3D<float> c = Position(skybox, (int)skybox.Indices[t + 2]);

                // a kockat belulrol latjuk: a haromszog "elolapja" a kozeppont fele nez
                Vector3D<float> faceDirection = Vector3D.Cross(b - a, c - a);
                Assert.True(Vector3D.Dot(faceDirection, -a) > 0, $"A(z) {t / 3}. haromszog kifele nez.");
            }
        }

        [Fact]
        public void Skybox_EachFaceSamplesItsCrossCell()
        {
            // a 4x3-as kereszt: felul +Y, alul -Y, a kozepso sorban balrol -X, -Z, +X, +Z
            MeshData skybox = SkyboxGeometry.Create(Width, Height);
            Assert.NotEmpty(skybox.Indices);

            for (int t = 0; t < skybox.Indices.Length; t += 3)
            {
                int[] corners = [(int)skybox.Indices[t], (int)skybox.Indices[t + 1], (int)skybox.Indices[t + 2]];
                (int column, int row) = ExpectedCell(corners.Select(i => Position(skybox, i)).ToArray());

                foreach (int corner in corners)
                {
                    Vector2D<float> uv = Uv(skybox, corner);
                    Assert.InRange(uv.X, column / 4f, (column + 1) / 4f);
                    Assert.InRange(uv.Y, row / 3f, (row + 1) / 3f);
                }
            }
        }

        [Fact]
        public void Skybox_UvsAreInsetFromCellEdges()
        {
            // linearis szuresnel a cellahataron a szomszedos cella szine beszivarogna (latszo varrat)
            MeshData skybox = SkyboxGeometry.Create(Width, Height);
            Assert.NotEmpty(skybox.Indices);

            for (int i = 0; i < skybox.VertexCount; i++)
            {
                Vector2D<float> uv = Uv(skybox, i);

                Assert.True(DistanceToNearestInteger(uv.X * 4f) >= 4f * 0.5f / Width - 1e-6f, $"A(z) {i}. csucs u-ja a cellahataron van.");
                Assert.True(DistanceToNearestInteger(uv.Y * 3f) >= 3f * 0.5f / Height - 1e-6f, $"A(z) {i}. csucs v-je a cellahataron van.");
            }
        }

        // --- segedfuggvenyek ---

        /// <summary>A haromszog melyik lapon fekszik (amelyik koordinataja mindharom csucsnal +-1), es az melyik cella.</summary>
        private static (int column, int row) ExpectedCell(Vector3D<float>[] p)
        {
            if (p.All(v => v.Y > 0.99f)) return (1, 0);  // +Y: fent
            if (p.All(v => v.Y < -0.99f)) return (1, 2); // -Y: lent
            if (p.All(v => v.X < -0.99f)) return (0, 1); // -X
            if (p.All(v => v.Z < -0.99f)) return (1, 1); // -Z
            if (p.All(v => v.X > 0.99f)) return (2, 1);  // +X
            if (p.All(v => v.Z > 0.99f)) return (3, 1);  // +Z
            throw new InvalidOperationException("A haromszog nem a [-1, 1] kocka egyik lapjan fekszik.");
        }

        private static float DistanceToNearestInteger(float value)
        {
            return MathF.Abs(value - MathF.Round(value));
        }

        private static Vector3D<float> Position(MeshData data, int vertex)
        {
            int o = vertex * MeshData.FloatsPerVertex;
            return new Vector3D<float>(data.Vertices[o], data.Vertices[o + 1], data.Vertices[o + 2]);
        }

        private static Vector2D<float> Uv(MeshData data, int vertex)
        {
            int o = vertex * MeshData.FloatsPerVertex + 6;
            return new Vector2D<float>(data.Vertices[o], data.Vertices[o + 1]);
        }
    }
}
