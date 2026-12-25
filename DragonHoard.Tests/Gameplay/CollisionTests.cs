using DragonHoard.Gameplay;

namespace DragonHoard.Tests.Gameplay
{
    public class CollisionTests
    {
        [Fact]
        public void SpheresOverlap_TouchingCounts_ApartDoesNot()
        {
            Assert.True(Collision.SpheresOverlap(new(0f, 0f, 0f), 1f, new(2f, 0f, 0f), 1f));
            Assert.False(Collision.SpheresOverlap(new(0f, 0f, 0f), 1f, new(2.01f, 0f, 0f), 1f));
        }

        [Fact]
        public void SpheresOverlap_Overlapping()
        {
            Assert.True(Collision.SpheresOverlap(new(0f, 0f, 0f), 1f, new(1f, 0f, 0f), 1f));
        }
    }
}
