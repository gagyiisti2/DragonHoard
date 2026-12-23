using DragonHoard.Rendering.Cameras;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Rendering
{
    public class CameraMathTests
    {
        private const float Epsilon = 1e-5f;

        [Fact]
        public void AspectRatio_UsesWidthOverHeight()
        {
            float aspect = CameraMath.AspectRatio(new Vector2D<int>(1280, 720));

            Assert.InRange(aspect, 16f / 9f - Epsilon, 16f / 9f + Epsilon);
        }

        [Fact]
        public void AspectRatio_ZeroHeight_ReturnsOne()
        {
            // minimalizalt ablaknal a framebuffer magassaga 0 - nem szabad nullaval osztani
            Assert.Equal(1f, CameraMath.AspectRatio(new Vector2D<int>(800, 0)));
        }
    }
}
