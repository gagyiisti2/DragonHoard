using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class FlightControllerTests
    {
        private const float Epsilon = 1e-4f;

        private static void AssertNear(float expected, float actual, float tolerance = Epsilon) =>
            Assert.True(MathF.Abs(expected - actual) < tolerance, $"expected {expected}, actual {actual}");

        private static Transform StartTransform() => new() { Position = new(0f, 10f, 0f) };

        private static void Repeat(FlightController flight, Transform t, FlightInput input, int steps, float dt = 0.1f)
        {
            for (int i = 0; i < steps; i++)
                flight.Update(t, input, dt);
        }

        [Fact]
        public void NoInput_FliesForwardAtCruiseSpeed()
        {
            var flight = new FlightController();
            Transform t = StartTransform();

            flight.Update(t, default, 0.5f);

            // 10 egyseg/s * 0.5 s = 5 egyseg a +Z iranyba
            Assert.True((new Vector3D<float>(0f, 10f, 5f) - t.Position).Length < Epsilon, $"actual {t.Position}");
        }

        [Fact]
        public void TurnRight_TurnsTowardMinusX()
        {
            // +Z fele nezve, Y felfele: a kepernyon jobbra a -X van
            var flight = new FlightController();
            Transform t = StartTransform();

            flight.Update(t, new FlightInput(Turn: 1f, Climb: 0f, Throttle: 0f), 0.5f);

            Assert.True(t.Forward.X < 0f, $"Forward {t.Forward}");
        }

        [Fact]
        public void Climb_IsClampedToMaxPitch()
        {
            var flight = new FlightController();
            Transform t = StartTransform();

            Repeat(flight, t, new FlightInput(0f, 1f, 0f), steps: 100);

            AssertNear(FlightController.MaxPitch, t.Pitch);
        }

        [Fact]
        public void NoClimbInput_ReturnsToLevelWithoutOvershoot()
        {
            var flight = new FlightController();
            Transform t = StartTransform();
            t.Pitch = 0.5f;

            flight.Update(t, default, 0.1f);
            AssertNear(0.5f - FlightController.PitchReturnRate * 0.1f, t.Pitch);

            Repeat(flight, t, default, steps: 100);
            Assert.Equal(0f, t.Pitch);
        }

        [Fact]
        public void Throttle_KeepsSpeedWithinLimits()
        {
            var flight = new FlightController();
            Transform t = StartTransform();

            Repeat(flight, t, new FlightInput(0f, 0f, 1f), steps: 100);
            Assert.Equal(FlightController.MaxSpeed, flight.Speed);

            Repeat(flight, t, new FlightInput(0f, 0f, -1f), steps: 100);
            Assert.Equal(FlightController.MinSpeed, flight.Speed);
        }

        [Fact]
        public void Dive_NeverGoesBelowMinAltitude()
        {
            var flight = new FlightController();
            var t = new Transform { Position = new(0f, 2f, 0f) };

            Repeat(flight, t, new FlightInput(0f, -1f, 0f), steps: 50);

            Assert.Equal(FlightController.MinAltitude, t.Position.Y);
        }

        [Fact]
        public void InputAboveOne_IsClamped()
        {
            Transform clamped = StartTransform();
            Transform normal = StartTransform();

            new FlightController().Update(clamped, new FlightInput(5f, 5f, 5f), 0.1f);
            new FlightController().Update(normal, new FlightInput(1f, 1f, 1f), 0.1f);

            Assert.Equal(normal.Yaw, clamped.Yaw);
            Assert.Equal(normal.Pitch, clamped.Pitch);
            Assert.Equal(normal.Position, clamped.Position);
        }

        [Fact]
        public void Bank_FollowsTurnAndLevelsOut()
        {
            var flight = new FlightController();
            Transform t = StartTransform();

            Repeat(flight, t, new FlightInput(1f, 0f, 0f), steps: 50);
            AssertNear(FlightController.MaxBank, t.Roll, tolerance: 0.01f);

            Repeat(flight, t, default, steps: 50);
            AssertNear(0f, t.Roll, tolerance: 0.01f);
        }

        [Fact]
        public void LargeDt_StaysWithinLimits()
        {
            // egy kepkocka-akadas (2 s) se vigye ki a korlatokbol
            var flight = new FlightController();
            Transform t = StartTransform();

            flight.Update(t, new FlightInput(1f, 1f, 1f), 2f);

            Assert.True(t.Pitch <= FlightController.MaxPitch);
            Assert.True(t.Roll <= FlightController.MaxBank + 1e-6f);
            Assert.True(flight.Speed <= FlightController.MaxSpeed);
            Assert.False(float.IsNaN(t.Position.X) || float.IsNaN(t.Position.Y) || float.IsNaN(t.Position.Z));
        }
    }
}
