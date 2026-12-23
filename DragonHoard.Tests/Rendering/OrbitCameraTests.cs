using DragonHoard.Rendering.Cameras;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class OrbitCameraTests
    {
        private const float Epsilon = 1e-4f;

        [Fact]
        public void Position_YawZeroPitchZero_IsOnPositiveZ()
        {
            var camera = new OrbitCamera(Vector3D<float>.Zero, 10f, 0f, 0f);

            AssertVectorEqual(new Vector3D<float>(0f, 0f, 10f), camera.Position);
        }

        [Fact]
        public void Position_Yaw90_IsOnPositiveX()
        {
            var camera = new OrbitCamera(Vector3D<float>.Zero, 10f, MathF.PI / 2f, 0f);

            AssertVectorEqual(new Vector3D<float>(10f, 0f, 0f), camera.Position);
        }

        [Fact]
        public void Position_IsRelativeToTarget()
        {
            var camera = new OrbitCamera(new Vector3D<float>(1f, 2f, 3f), 10f, 0f, 0f);

            AssertVectorEqual(new Vector3D<float>(1f, 2f, 13f), camera.Position);
        }

        [Fact]
        public void Rotate_ClampsPitch()
        {
            var camera = new OrbitCamera(Vector3D<float>.Zero, 10f, 0f, 0f);

            camera.Rotate(0f, 10f);
            Assert.InRange(camera.Pitch, OrbitCamera.MaxPitch - Epsilon, OrbitCamera.MaxPitch + Epsilon);

            camera.Rotate(0f, -20f);
            Assert.InRange(camera.Pitch, -OrbitCamera.MaxPitch - Epsilon, -OrbitCamera.MaxPitch + Epsilon);
        }

        [Fact]
        public void Zoom_ClampsDistance()
        {
            var camera = new OrbitCamera(Vector3D<float>.Zero, 10f, 0f, 0f);

            camera.Zoom(0.0001f);
            Assert.Equal(OrbitCamera.MinDistance, camera.Distance);

            camera.Zoom(100000f);
            Assert.Equal(OrbitCamera.MaxDistance, camera.Distance);
        }

        private static void AssertVectorEqual(Vector3D<float> expected, Vector3D<float> actual)
        {
            Assert.InRange(actual.X, expected.X - Epsilon, expected.X + Epsilon);
            Assert.InRange(actual.Y, expected.Y - Epsilon, expected.Y + Epsilon);
            Assert.InRange(actual.Z, expected.Z - Epsilon, expected.Z + Epsilon);
        }
    }
}
