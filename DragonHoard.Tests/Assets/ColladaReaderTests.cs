using DragonHoard.Assets;
using DragonHoard.Rendering;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Assets
{
    public class ColladaReaderTests
    {
        private const float Epsilon = 1e-4f;

        private static readonly ResourceLoader Loader = new(typeof(ColladaReaderTests).Assembly, "DragonHoard.Tests");

        private static MeshData Load(string fileName, int texcoordSet = 0) =>
            ColladaReader.Read(Loader.ReadText($"TestResources/Collada/{fileName}"), texcoordSet);

        // egy csucs 8 float: pozicio (0-2), normal (3-5), uv (6-7)
        private static Vector3D<float> Pos(MeshData m, int i) =>
            new(m.Vertices[i * 8], m.Vertices[i * 8 + 1], m.Vertices[i * 8 + 2]);

        private static Vector3D<float> Normal(MeshData m, int i) =>
            new(m.Vertices[i * 8 + 3], m.Vertices[i * 8 + 4], m.Vertices[i * 8 + 5]);

        private static Vector2D<float> Uv(MeshData m, int i) =>
            new(m.Vertices[i * 8 + 6], m.Vertices[i * 8 + 7]);

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        private static void AssertClose(Vector2D<float> expected, Vector2D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        [Fact]
        public void Polylist_QuadIsFanTriangulated_LinesIgnored()
        {
            MeshData m = Load("quad.dae");

            Assert.Equal(4, m.VertexCount);
            Assert.Equal(new uint[] { 0, 1, 2, 0, 2, 3 }, m.Indices);
        }

        [Fact]
        public void NodeTransforms_AreAppliedInDocumentOrder()
        {
            // translate 10, majd rotate Z 90: p' = T(R(p)) -> eloszor forgat, aztan tol
            MeshData m = Load("quad.dae");

            AssertClose(new(10, 0, 0), Pos(m, 0));
            AssertClose(new(10, 1, 0), Pos(m, 1));
            AssertClose(new(9, 1, 0), Pos(m, 2));
            AssertClose(new(9, 0, 0), Pos(m, 3));
            for (int i = 0; i < m.VertexCount; i++)
                AssertClose(new(0, 0, 1), Normal(m, i));
        }

        [Fact]
        public void TexcoordSet_SelectsSetAndFlipsV()
        {
            AssertClose(new(1f, 0f), Uv(Load("quad.dae", texcoordSet: 0), 2));
            AssertClose(new(0.5f, 0.75f), Uv(Load("quad.dae", texcoordSet: 1), 2));
        }

        [Fact]
        public void MissingTexcoordSet_Throws()
        {
            var ex = Assert.Throws<InvalidDataException>(() => Load("quad.dae", texcoordSet: 2));

            Assert.Contains("TEXCOORD set 2", ex.Message);
        }

        [Fact]
        public void InstanceController_UsesSkinSourceAndBindShape_ZUpConverted()
        {
            MeshData m = Load("skinned.dae");

            Assert.Equal(3, m.VertexCount);
            AssertClose(new(0, 5, 0), Pos(m, 0));
            AssertClose(new(1, 5, 0), Pos(m, 1));
            AssertClose(new(0, 5, -1), Pos(m, 2));
            for (int i = 0; i < m.VertexCount; i++)
            {
                AssertClose(new(0, 1, 0), Normal(m, i));
                AssertClose(new(0, 0), Uv(m, i));
            }
        }

        [Fact]
        public void Winding_MatchesNormal_AfterAxisConversion()
        {
            MeshData m = Load("skinned.dae");

            Vector3D<float> p0 = Pos(m, (int)m.Indices[0]);
            Vector3D<float> p1 = Pos(m, (int)m.Indices[1]);
            Vector3D<float> p2 = Pos(m, (int)m.Indices[2]);
            Vector3D<float> faceNormal = Vector3D.Cross(p1 - p0, p2 - p0);

            Assert.True(Vector3D.Dot(faceNormal, Normal(m, (int)m.Indices[0])) > 0f);
        }

        [Fact]
        public void SceneWithoutTriangles_Throws()
        {
            const string xml = """
                <?xml version="1.0" encoding="utf-8"?>
                <COLLADA xmlns="http://www.collada.org/2005/11/COLLADASchema" version="1.4.1">
                  <library_visual_scenes><visual_scene id="Empty"/></library_visual_scenes>
                  <scene><instance_visual_scene url="#Empty"/></scene>
                </COLLADA>
                """;

            Assert.Throws<InvalidDataException>(() => ColladaReader.Read(xml));
        }
    }
}
