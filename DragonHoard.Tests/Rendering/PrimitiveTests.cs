using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class PrimitiveTests
    {
        private const float Epsilon = 1e-5f;

        [Fact]
        public void Cube_Has24VerticesAnd36Indicies()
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

    }
}
