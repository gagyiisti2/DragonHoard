using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class TransformTests
    {
        private const float Epsilon = 1e-4f;

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        [Fact]
        public void Forward_AtZeroAngles_IsPlusZ()
        {
            AssertClose(Vector3D<float>.UnitZ, new Transform().Forward);
        }

        [Fact]
        public void Forward_Yaw90_IsPlusX()
        {
            var t = new Transform { Yaw = MathF.PI / 2f };

            AssertClose(Vector3D<float>.UnitX, t.Forward);
        }

        [Fact]
        public void Forward_PositivePitch_PointsUp()
        {
            var t = new Transform { Pitch = 0.3f };

            AssertClose(new(0f, MathF.Sin(0.3f), MathF.Cos(0.3f)), t.Forward);
        }

        [Fact]
        public void Forward_MatchesModelMatrix()
        {
            var t = new Transform
            {
                Position = new(1f, 2f, 3f),
                Yaw = 0.7f,
                Pitch = 0.3f,
                Roll = 0.5f,
                Scale = 2f,
            };
            Matrix4X4<float> m = t.ModelMatrix;

            // sorvektorosan a lokalis +Z (0,0,1,0) kepe a matrix harmadik sora
            Vector3D<float> modelForward = Vector3D.Normalize(new Vector3D<float>(m.M31, m.M32, m.M33));

            AssertClose(t.Forward, modelForward);
        }

        [Fact]
        public void ModelMatrix_MovesOriginToPosition()
        {
            var t = new Transform { Position = new(1f, 2f, 3f), Yaw = 0.7f, Pitch = 0.3f, Roll = 0.5f, Scale = 2f };
            Matrix4X4<float> m = t.ModelMatrix;

            // az origo (0,0,0,1) kepe a negyedik sor
            AssertClose(new(1f, 2f, 3f), new(m.M41, m.M42, m.M43));
        }
    }
}
