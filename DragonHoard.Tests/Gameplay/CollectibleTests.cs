using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class CollectibleTests
    {
        [Fact]
        public void Collectible_BobsAroundBase()
        {
            var coin = new Collectible(CollectibleKind.Gold, new Vector3D<float>(10f, 15f, -20f));

            for (int i = 0; i <= 100; i++)
            {
                Vector3D<float> p = coin.Position(i * 0.1f);
                Assert.Equal(10f, p.X);
                Assert.Equal(-20f, p.Z);
                Assert.True(MathF.Abs(p.Y - 15f) <= Collectible.BobAmplitude + 1e-5f, $"t = {i * 0.1f}: y = {p.Y}");
            }
        }

        [Fact]
        public void Collectible_SpinsLinearly()
        {
            var coin = new Collectible(CollectibleKind.Gold, Vector3D<float>.Zero);

            Assert.Equal(0f, coin.SpinAngle(0f));
            Assert.True(MathF.Abs(coin.SpinAngle(1.5f) - 3f) < 1e-5f);
        }
    }
}
