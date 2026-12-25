using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class WorldBoundsTests
    {
        private const float Epsilon = 1e-3f;

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        [Fact]
        public void Clamp_InsideWorld_Unchanged()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            AssertClose(new(10f, 20f, -30f), WorldBounds.Clamp(new(10f, 20f, -30f), layout));
        }

        [Fact]
        public void Clamp_OutsideRadius_PullsBackSameDirection()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            // vizszintes tavolsag 500 -> 190-re, ugyanabba az iranyba (0.38-szoros), a magassag marad
            AssertClose(new(114f, 20f, 152f), WorldBounds.Clamp(new(300f, 20f, 400f), layout));
        }

        [Fact]
        public void Clamp_AboveCeiling_CapsAltitude()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            Assert.Equal(WorldLayout.MaxAltitude, WorldBounds.Clamp(new(0f, 120f, 0f), layout).Y);
        }

        [Fact]
        public void Clamp_InsideVolcano_LiftsOntoSurface()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            Vector3D<float> clamped = WorldBounds.Clamp(new(-90f, 10f, 60f), layout);

            Assert.True(MathF.Abs(clamped.Y - (35f + FlightController.MinAltitude)) < Epsilon, $"y = {clamped.Y}");
        }
    }
}
