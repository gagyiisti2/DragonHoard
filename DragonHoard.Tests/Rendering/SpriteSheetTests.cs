using DragonHoard.Rendering;

namespace DragonHoard.Tests.Rendering
{
    public class SpriteSheetTests
    {
        [Fact]
        public void FrameAt_AdvancesAndWraps()
        {
            Assert.Equal(0, SpriteSheet.FrameAt(0f, 24f, 25));
            Assert.Equal(12, SpriteSheet.FrameAt(0.5f, 24f, 25));   // 0.5 * 24 = 12
            Assert.Equal(1, SpriteSheet.FrameAt(1.1f, 24f, 25));    // 26.4 -> 26 -> 26 mod 25 = 1
        }

        [Fact]
        public void FrameAt_NegativeAgeIsZero()
        {
            Assert.Equal(0, SpriteSheet.FrameAt(-1f, 24f, 25));
        }
    }
}
