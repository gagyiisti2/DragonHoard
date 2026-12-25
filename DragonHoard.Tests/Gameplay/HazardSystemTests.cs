using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class HazardSystemTests
    {
        private static readonly LavaArea Pool = new(new Vector3D<float>(0f, 0f, 0f), 10f);

        [Fact]
        public void Lava_LowOverPool_Damages()
        {
            var state = new GameState();

            bool inLava = HazardSystem.ApplyLava(new(3f, 2f, 0f), new[] { Pool }, 0.5f, state);

            Assert.True(inLava);
            Assert.Equal(87.5f, state.Health); // 25 / s * 0.5 s
        }

        [Fact]
        public void Lava_AboveOrBesidePool_NoDamage()
        {
            var state = new GameState();

            // pontosan a sebzesi magassagban mar nem sebez
            Assert.False(HazardSystem.ApplyLava(new(3f, 4f, 0f), new[] { Pool }, 0.5f, state));
            // alacsonyan, de a folton kivul
            Assert.False(HazardSystem.ApplyLava(new(11f, 2f, 0f), new[] { Pool }, 0.5f, state));

            Assert.Equal(GameState.MaxHealth, state.Health);
        }

        [Fact]
        public void Lava_OverlappingAreas_DamageOnce()
        {
            var state = new GameState();

            HazardSystem.ApplyLava(new(3f, 2f, 0f), new[] { Pool, Pool }, 0.5f, state);

            Assert.Equal(87.5f, state.Health);
        }
    }
}
