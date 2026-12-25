using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class PickupSystemTests
    {
        private const float Time = 0.7f;

        [Fact]
        public void Pickup_TouchingItems_AreCollected()
        {
            var state = new GameState();
            var gold = new Collectible(CollectibleKind.Gold, new Vector3D<float>(0f, 10f, 0f));
            var energy = new Collectible(CollectibleKind.Energy, new Vector3D<float>(0f, 10f, 1f));

            // a sarkany pontosan az erme (lebego) helyen
            int collected = PickupSystem.CollectTouching(gold.Position(Time), new[] { gold, energy }, Time, state);

            Assert.Equal(2, collected);
            Assert.True(gold.IsCollected);
            Assert.True(energy.IsCollected);
            Assert.Equal(1, state.Gold);
            Assert.Equal(1, state.Energy);
        }

        [Fact]
        public void Pickup_FarItem_IsIgnored()
        {
            var state = new GameState();
            var gold = new Collectible(CollectibleKind.Gold, new Vector3D<float>(0f, 10f, 0f));

            int collected = PickupSystem.CollectTouching(gold.Position(Time) + new Vector3D<float>(10f, 0f, 0f),
                new[] { gold }, Time, state);

            Assert.Equal(0, collected);
            Assert.False(gold.IsCollected);
            Assert.Equal(0, state.Gold);
        }

        [Fact]
        public void Pickup_AlreadyCollected_NotCountedTwice()
        {
            var state = new GameState();
            var gold = new Collectible(CollectibleKind.Gold, new Vector3D<float>(0f, 10f, 0f));
            Vector3D<float> dragon = gold.Position(Time);

            Assert.Equal(1, PickupSystem.CollectTouching(dragon, new[] { gold }, Time, state));
            Assert.Equal(0, PickupSystem.CollectTouching(dragon, new[] { gold }, Time, state));
            Assert.Equal(1, state.Gold);
        }

        [Fact]
        public void Pickup_AfterGameOver_DoesNothing()
        {
            var state = new GameState();
            state.TakeDamage(100f);
            var gold = new Collectible(CollectibleKind.Gold, new Vector3D<float>(0f, 10f, 0f));

            int collected = PickupSystem.CollectTouching(gold.Position(Time), new[] { gold }, Time, state);

            Assert.Equal(0, collected);
            Assert.False(gold.IsCollected);
        }
    }
}
