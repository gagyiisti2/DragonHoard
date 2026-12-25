using DragonHoard.UI;

namespace DragonHoard.Tests.UI
{
    public class HudFormatTests
    {
        [Fact]
        public void Time_RoundsUpAndClampsAtZero()
        {
            Assert.Equal("2:42", HudFormat.Time(161.2f));
            Assert.Equal("1:00", HudFormat.Time(59.99f));
            Assert.Equal("0:00", HudFormat.Time(0f));
            Assert.Equal("0:00", HudFormat.Time(-3f));
        }
    }
}
