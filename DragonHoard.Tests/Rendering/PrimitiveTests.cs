using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class PrimitiveTests
    {
        private const float Epsilon = 1e-5f;

        [Fact]
        public void Cube_Has24VerticesAnd36Indices()
        {
            MeshData cube = Primitives.Cube();

            Assert.Equal(24, cube.VertexCount);
            Assert.Equal(36, cube.Indices.Length);
        }

        [Fact]
        public void Cube_NormalsAreUnitAndPointOutward()
        {
            MeshData cube = Primitives.Cube();
            Assert.NotEmpty(cube.Indices);

            for(int i = 0; i < cube.VertexCount; i++)
            {
                Vector3D<float> normal = Normal(cube, i);

                Assert.InRange(normal.Length, 1f - Epsilon, 1f + Epsilon);
                // kifele mutat: a kocka kozeppontjabol a csucs fele nezo vektorral egy iranyba esik
                Assert.True(Vector3D.Dot(normal, Position(cube, i)) > 0, $"A(z) {i}. csucs normalja befele mutat.");
            }

        }

        [Fact]
        public void Cube_UvsAreInZeroOneRange()
        {
            MeshData cube = Primitives.Cube();
            Assert.NotEmpty(cube.Indices);

            for (int i = 0; i < cube.VertexCount; i++)
            {
                Vector2D<float> uv = Uv(cube, i);

                Assert.InRange(uv.X, 0f, 1f);
                Assert.InRange(uv.Y, 0f, 1f);
            }
        }

        [Fact]
        public void Cube_TrianglesAreCounterClockwiseFromOutside()
        {
            MeshData cube = Primitives.Cube();
            Assert.NotEmpty(cube.Indices);

            for (int t = 0; t < cube.Indices.Length; t+=3)
            {
                int ia = (int)cube.Indices[t];
                Vector3D<float> a = Position(cube, ia);
                Vector3D<float> b = Position(cube, (int)cube.Indices[t + 1]);
                Vector3D<float> c = Position(cube, (int)cube.Indices[t + 2]);

                // ha kivulrol nezve az oramutatoval ellentetes a sorrend, a vektorialis szorzat a normal iranyaba mutat
                Vector3D<float> faceDirection = Vector3D.Cross(b - a, c - a);
                Assert.True(Vector3D.Dot(faceDirection, Normal(cube, ia)) > 0, $"A(z) {t / 3}. haromszog rossz koruljarasu.");
            }

        }

        [Fact]
        public void Plane_HasFourVerticesAndTwoTriangles()
        {
            MeshData plane = Primitives.Plane(10f, 2f);

            Assert.Equal(4, plane.VertexCount);
            Assert.Equal(6, plane.Indices.Length);
        }

        [Fact]
        public void Plane_NormalsPointUp_AndWindingIsCcwFromAbove()
        {
            MeshData plane = Primitives.Plane(10f, 2f);
            float[] v = plane.Vertices;

            for (int i = 0; i < plane.VertexCount; i++)
            {
                int o = i * MeshData.FloatsPerVertex;
                Assert.Equal(new[] { 0f, 1f, 0f }, v[(o + 3)..(o + 6)]);
            }

            // felulrol nezve CCW: a haromszog lapnormalja is felfele mutat
            for (int t = 0; t < plane.Indices.Length; t += 3)
            {
                Vector3D<float> p0 = PositionOf(plane, plane.Indices[t]);
                Vector3D<float> p1 = PositionOf(plane, plane.Indices[t + 1]);
                Vector3D<float> p2 = PositionOf(plane, plane.Indices[t + 2]);

                Assert.True(Vector3D.Cross(p1 - p0, p2 - p0).Y > 0f);
            }
        }

        [Fact]
        public void Plane_SpansHalfSizeAndRepeatsUv()
        {
            MeshData plane = Primitives.Plane(10f, 2f);
            float[] v = plane.Vertices;
            var xs = new List<float>(); var ys = new List<float>(); var zs = new List<float>();
            var us = new List<float>(); var vs = new List<float>();

            for (int o = 0; o < v.Length; o += MeshData.FloatsPerVertex)
            {
                xs.Add(v[o]); ys.Add(v[o + 1]); zs.Add(v[o + 2]);
                us.Add(v[o + 6]); vs.Add(v[o + 7]);
            }

            Assert.Equal(-5f, xs.Min()); Assert.Equal(5f, xs.Max());
            Assert.Equal(-5f, zs.Min()); Assert.Equal(5f, zs.Max());
            Assert.All(ys, y => Assert.Equal(0f, y));
            Assert.Equal(0f, us.Min()); Assert.Equal(2f, us.Max());
            Assert.Equal(0f, vs.Min()); Assert.Equal(2f, vs.Max());
        }

        /// Seged fuggvenyek:
        /// 
        private static Vector3D<float> Position(MeshData data, int vertex)
        {
            int o = vertex * MeshData.FloatsPerVertex;
            return new Vector3D<float>(data.Vertices[o], data.Vertices[o + 1], data.Vertices[o + 2]);
        }

        private static Vector3D<float> Normal(MeshData data, int vertex)
        {
            int o = vertex * MeshData.FloatsPerVertex + 3;
            return new Vector3D<float>(data.Vertices[o], data.Vertices[o + 1], data.Vertices[o + 2]);
        }

        private static Vector2D<float> Uv(MeshData data, int vertex)
        {
            int o = vertex * MeshData.FloatsPerVertex + 6;
            return new Vector2D<float>(data.Vertices[o], data.Vertices[o + 1]);
        }

        private static Vector3D<float> PositionOf(MeshData mesh, uint index)
        {
            int o = (int)index * MeshData.FloatsPerVertex;
            return new(mesh.Vertices[o], mesh.Vertices[o + 1], mesh.Vertices[o + 2]);
        }

    }
}
