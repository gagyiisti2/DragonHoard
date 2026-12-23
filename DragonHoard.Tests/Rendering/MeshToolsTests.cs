using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class MeshToolsTests
    {
        private const float Epsilon = 1e-5f;

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        // ket csucs ugyanazzal a normallal (0,0,1) es uv-val (0.25, 0.75)
        private static MeshData TwoVertices(Vector3D<float> a, Vector3D<float> b) => new(
            new float[]
            {
                a.X, a.Y, a.Z, 0f, 0f, 1f, 0.25f, 0.75f,
                b.X, b.Y, b.Z, 0f, 0f, 1f, 0.25f, 0.75f,
            },
            new uint[] { 0, 1, 0 });

        [Fact]
        public void Bounds_OfUnitCube_IsHalfExtents()
        {
            var (min, max) = MeshTools.Bounds(Primitives.Cube());

            AssertClose(new(-0.5f, -0.5f, -0.5f), min);
            AssertClose(new(0.5f, 0.5f, 0.5f), max);
        }

        [Fact]
        public void Normalize_CentersAndScalesLargestExtent()
        {
            // kiterjedes (2, 4, 0): a legnagyobb 4 -> 8-ra skalazva ketszeres, a kozep (1, 2, 0) az origoba
            MeshData result = MeshTools.Normalize(TwoVertices(new(0, 0, 0), new(2, 4, 0)), targetSize: 8f);

            float[] v = result.Vertices;
            AssertClose(new(-2, -4, 0), new(v[0], v[1], v[2]));
            AssertClose(new(2, 4, 0), new(v[8], v[9], v[10]));

            // normal es uv valtozatlan
            Assert.Equal(new[] { 0f, 0f, 1f, 0.25f, 0.75f }, v[3..8]);
            Assert.Equal(new[] { 0f, 0f, 1f, 0.25f, 0.75f }, v[11..16]);
            Assert.Equal(new uint[] { 0, 1, 0 }, result.Indices);
        }

        [Fact]
        public void Normalize_DoesNotModifyInput()
        {
            MeshData input = TwoVertices(new(0, 0, 0), new(2, 4, 0));
            float[] before = (float[])input.Vertices.Clone();

            MeshTools.Normalize(input, targetSize: 8f);

            Assert.Equal(before, input.Vertices);
        }

        [Fact]
        public void Normalize_ZeroSizeMesh_Throws()
        {
            MeshData point = TwoVertices(new(1, 1, 1), new(1, 1, 1));

            Assert.Throws<InvalidDataException>(() => MeshTools.Normalize(point, targetSize: 8f));
        }
    }
}
