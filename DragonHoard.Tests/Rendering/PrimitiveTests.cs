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

        // minden nem elfajult haromszog lapnormalja ugyanarra nez, mint az elso csucsanak normalja
        private static void AssertCcwFromOutside(MeshData mesh)
        {
            for (int t = 0; t < mesh.Indices.Length; t += 3)
            {
                Vector3D<float> p0 = PositionOf(mesh, mesh.Indices[t]);
                Vector3D<float> p1 = PositionOf(mesh, mesh.Indices[t + 1]);
                Vector3D<float> p2 = PositionOf(mesh, mesh.Indices[t + 2]);
                Vector3D<float> cross = Vector3D.Cross(p1 - p0, p2 - p0);

                // elfajult haromszog (a gomb polusainal): nincs iranya
                if (cross.Length < 1e-6f)
                    continue;

                Vector3D<float> n0 = Normal(mesh, (int)mesh.Indices[t]);
                Assert.True(Vector3D.Dot(cross, n0) > 0f, $"triangle {t / 3} faces the wrong way");
            }
        }

        [Fact]
        public void Sphere_Counts()
        {
            MeshData sphere = Primitives.Sphere(1f, 8, 4);

            Assert.Equal(45, sphere.VertexCount);   // (8 + 1) * (4 + 1)
            Assert.Equal(192, sphere.Indices.Length); // 8 * 4 * 6
        }

        [Fact]
        public void Sphere_VerticesOnRadius_NormalsRadial()
        {
            MeshData sphere = Primitives.Sphere(2f, 8, 4);

            for (int i = 0; i < sphere.VertexCount; i++)
            {
                Vector3D<float> p = Position(sphere, i);
                Assert.True(MathF.Abs(p.Length - 2f) < Epsilon, $"vertex {i} at distance {p.Length}");
                Assert.True((Normal(sphere, i) - p / 2f).Length < Epsilon, $"vertex {i} normal {Normal(sphere, i)}");
            }
        }

        [Fact]
        public void Sphere_IsCcwFromOutside()
        {
            AssertCcwFromOutside(Primitives.Sphere(1f, 8, 4));
        }

        [Fact]
        public void Cylinder_Counts()
        {
            MeshData cylinder = Primitives.Cylinder(1f, 2f, 8);

            Assert.Equal(38, cylinder.VertexCount);  // palast 2*(8+1) + 2 fedolap * (1 + 8+1)
            Assert.Equal(96, cylinder.Indices.Length); // palast 6*8 + 2 * 3*8
        }

        [Fact]
        public void Cylinder_IsCcwFromOutside_AndSpansHeight()
        {
            MeshData cylinder = Primitives.Cylinder(1f, 2f, 8);
            AssertCcwFromOutside(cylinder);

            var ys = Enumerable.Range(0, cylinder.VertexCount).Select(i => Position(cylinder, i).Y).ToList();
            Assert.True(MathF.Abs(ys.Min() + 1f) < Epsilon);
            Assert.True(MathF.Abs(ys.Max() - 1f) < Epsilon);
        }

        [Fact]
        public void Frustum_Counts()
        {
            MeshData frustum = Primitives.Frustum(30f, 8f, 35f, 16, 4f);

            Assert.Equal(34, frustum.VertexCount);   // 2 * (16 + 1)
            Assert.Equal(96, frustum.Indices.Length); // 6 * 16
        }

        [Fact]
        public void Frustum_NormalsPointOutAndUp_IsCcwFromOutside()
        {
            MeshData frustum = Primitives.Frustum(30f, 8f, 35f, 16, 4f);

            for (int i = 0; i < frustum.VertexCount; i++)
            {
                Vector3D<float> p = Position(frustum, i);
                Vector3D<float> n = Normal(frustum, i);
                Assert.True(MathF.Abs(n.Length - 1f) < Epsilon, $"vertex {i} normal length {n.Length}");
                Assert.True(n.Y > 0f, $"vertex {i} normal {n} does not point up");
                Assert.True(p.X * n.X + p.Z * n.Z > 0f, $"vertex {i} normal {n} does not point outward");
            }

            AssertCcwFromOutside(frustum);
        }

        [Fact]
        public void Disk_Counts()
        {
            MeshData disk = Primitives.Disk(5f, 12, 1f);

            Assert.Equal(14, disk.VertexCount);    // kozeppont + 12 + 1 peremcsucs
            Assert.Equal(36, disk.Indices.Length); // 3 * 12
        }

        [Fact]
        public void Disk_NormalsUp_IsCcwFromAbove()
        {
            MeshData disk = Primitives.Disk(5f, 12, 1f);

            for (int i = 0; i < disk.VertexCount; i++)
                Assert.True((Normal(disk, i) - Vector3D<float>.UnitY).Length < Epsilon);

            AssertCcwFromOutside(disk);
        }

        [Fact]
        public void Quad_HasFourVerticesFacingPlusZ()
        {
            MeshData quad = Primitives.Quad();

            Assert.Equal(4, quad.VertexCount);
            Assert.Equal(6, quad.Indices.Length);
            for (int i = 0; i < quad.VertexCount; i++)
            {
                Vector3D<float> p = Position(quad, i);
                Assert.True((Normal(quad, i) - Vector3D<float>.UnitZ).Length < Epsilon);
                Assert.Equal(0f, p.Z);
                Assert.Equal(0.5f, MathF.Abs(p.X));
                Assert.Equal(0.5f, MathF.Abs(p.Y));
            }

            AssertCcwFromOutside(quad);
        }
    }
}
