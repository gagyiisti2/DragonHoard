using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class VolcanoLauncherTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly WorldLayout Layout = WorldLayout.Create(2026);

        [Fact]
        public void Launcher_FiresEachVolcanoWithinInterval()
        {
            var launcher = new VolcanoLauncher(Layout, seed: 2026);
            int fired = 0;

            // 2.99 s-ig egyik idozito sem jarhat le (a legrovidebb 3 s)
            for (int i = 0; i < 299; i++)
                fired += launcher.Update(0.01f).Count;
            Assert.Equal(0, fired);

            // 6.01 s-ig mind a negy vulkan legalabb egyszer lo (a leghosszabb idozites 6 s)
            for (int i = 299; i < 601; i++)
                fired += launcher.Update(0.01f).Count;
            Assert.True(fired >= 4, $"fired {fired}");
        }

        [Fact]
        public void Launcher_BombsStartAtCratersWithLaunchSpeed()
        {
            var launcher = new VolcanoLauncher(Layout, seed: 2026);
            var bombs = new List<Projectile>();
            for (int i = 0; i < 1000; i++)
                bombs.AddRange(launcher.Update(0.01f));

            Assert.NotEmpty(bombs);
            foreach (Projectile bomb in bombs)
            {
                Assert.Equal(ProjectileKind.LavaBomb, bomb.Kind);

                bool atCrater = Layout.Volcanoes.Any(v =>
                    (v.Position + new Vector3D<float>(0f, v.Height + 1f, 0f) - bomb.Position).Length < 0.01f);
                Assert.True(atCrater, $"bomb starts at {bomb.Position}");

                float sideSpeed = MathF.Sqrt(bomb.Velocity.X * bomb.Velocity.X + bomb.Velocity.Z * bomb.Velocity.Z);
                Assert.InRange(bomb.Velocity.Y, VolcanoLauncher.MinUpSpeed - Tolerance, VolcanoLauncher.MaxUpSpeed + Tolerance);
                Assert.InRange(sideSpeed, VolcanoLauncher.MinSideSpeed - Tolerance, VolcanoLauncher.MaxSideSpeed + Tolerance);
            }
        }
    }
}
