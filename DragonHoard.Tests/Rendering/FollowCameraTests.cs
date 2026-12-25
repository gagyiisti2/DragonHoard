using DragonHoard.Gameplay;
using DragonHoard.Rendering.Cameras;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class FollowCameraTests
    {
        private const float Epsilon = 1e-4f;

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual, float tolerance = Epsilon) =>
            Assert.True((expected - actual).Length < tolerance, $"expected {expected}, actual {actual}");

        // pont transzformacioja sorvektorosan: p * M
        private static Vector3D<float> TransformPoint(Vector3D<float> p, Matrix4X4<float> m) => new(
            p.X * m.M11 + p.Y * m.M21 + p.Z * m.M31 + m.M41,
            p.X * m.M12 + p.Y * m.M22 + p.Z * m.M32 + m.M42,
            p.X * m.M13 + p.Y * m.M23 + p.Z * m.M33 + m.M43);

        [Fact]
        public void ThirdPerson_Snap_IsBehindAndAbove()
        {
            var camera = new ThirdPersonCamera();

            camera.Snap(new Transform());

            // a sarkany +Z fele nez, tehat a mogotte levo hely -Z-ben van
            AssertClose(new(0f, 4f, -12f), camera.Position);
        }

        [Fact]
        public void ThirdPerson_IgnoresPitchForPlacement()
        {
            var camera = new ThirdPersonCamera();

            camera.Snap(new Transform { Pitch = 0.5f });

            AssertClose(new(0f, 4f, -12f), camera.Position);
        }

        [Fact]
        public void ThirdPerson_Follow_ConvergesToDesired()
        {
            var camera = new ThirdPersonCamera();
            var dragon = new Transform();
            camera.Snap(dragon);

            dragon.Position = new(0f, 0f, 20f);
            for (int i = 0; i < 100; i++)
                camera.Follow(dragon, 0.1f);

            AssertClose(new(0f, 4f, 8f), camera.Position, tolerance: 0.01f);
        }

        [Fact]
        public void ThirdPerson_Follow_ZeroDt_DoesNotMove()
        {
            var camera = new ThirdPersonCamera();
            var dragon = new Transform();
            camera.Snap(dragon);

            dragon.Position = new(0f, 0f, 20f);
            camera.Follow(dragon, 0f);

            AssertClose(new(0f, 4f, -12f), camera.Position);
        }

        [Fact]
        public void ThirdPerson_DragonIsInFrontOfCamera()
        {
            var camera = new ThirdPersonCamera();
            var dragon = new Transform { Position = new(5f, 10f, 3f), Yaw = 0.8f, Pitch = 0.2f };
            camera.Snap(dragon);

            // nezetterben a kamera a -Z iranyba nez: ami elotte van, annak Z-je negativ
            Vector3D<float> inView = TransformPoint(dragon.Position, camera.ViewMatrix);

            Assert.True(inView.Z < 0f, $"view-space position {inView}");
        }

        [Fact]
        public void FirstPerson_SitsAtHeadAndLooksForward()
        {
            var camera = new FirstPersonCamera();
            var dragon = new Transform();

            camera.Follow(dragon);

            AssertClose(new(0f, 0.5f, 1.8f), camera.Position);

            // a kamera elott 10 egysegre levo pont a nezet kozepen van, 10 egyseg melyen
            Vector3D<float> ahead = camera.Position + dragon.Forward * 10f;
            AssertClose(new(0f, 0f, -10f), TransformPoint(ahead, camera.ViewMatrix));
        }

        [Fact]
        public void CameraMode_Next_Toggles()
        {
            Assert.Equal(CameraMode.FirstPerson, CameraMode.ThirdPerson.Next());
            Assert.Equal(CameraMode.ThirdPerson, CameraMode.FirstPerson.Next());
        }
    }
}
