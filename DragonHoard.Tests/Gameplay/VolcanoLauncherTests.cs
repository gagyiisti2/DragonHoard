using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class VolcanoLauncherTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly WorldLayout Layout = WorldLayout.Create(2026);
        private static readonly Vector3D<float> FarPlayer = new(0f, 500f, 0f); // minden kilovotol messze (felfele)

        private static IEnumerable<Vector3D<float>> CraterPoints() =>
            Layout.Volcanoes.Select(v => v.Position + new Vector3D<float>(0f, v.Height + 1f, 0f));

        private static IEnumerable<Vector3D<float>> PoolPoints() =>
            Layout.LavaPools.Select(p => p.Center + new Vector3D<float>(0f, 1f, 0f));

        private static bool StartsAt(Projectile bomb, IEnumerable<Vector3D<float>> points) =>
            points.Any(p => (p - bomb.Position).Length < 0.01f);

        private static List<Projectile> Collect(VolcanoLauncher launcher, Vector3D<float> player, int steps)
        {
            var bombs = new List<Projectile>();
            for (int i = 0; i < steps; i++)
                bombs.AddRange(launcher.Update(0.01f, player));
            return bombs;
        }

        [Fact]
        public void Launcher_HasCraterAndPoolLaunchPoints()
        {
            var launcher = new VolcanoLauncher(Layout, seed: 2026);

            Assert.Equal(10, launcher.LaunchPoints.Count); // 4 krater + 6 lavafolt
            foreach (Vector3D<float> point in CraterPoints().Concat(PoolPoints()))
                Assert.Contains(launcher.LaunchPoints, p => (p - point).Length < 0.01f);
        }

        [Fact]
        public void Launcher_FiresNothingBeforeMinInterval()
        {
            // a legrovidebb idozites 3 s (vulkan), a lavafolte 4 s
            var launcher = new VolcanoLauncher(Layout, seed: 2026);

            Assert.Empty(Collect(launcher, FarPlayer, steps: 299));
        }

        [Fact]
        public void Launcher_EverySourceFiresWithinItsMaxInterval()
        {
            // a leghosszabb idozites 8 s (lavafolt): 8.01 s alatt mind a 10 kilovo legalabb egyszer lo
            var launcher = new VolcanoLauncher(Layout, seed: 2026);

            List<Projectile> bombs = Collect(launcher, FarPlayer, steps: 801);

            foreach (Vector3D<float> point in launcher.LaunchPoints)
                Assert.Contains(bombs, b => (b.Position - point).Length < 0.01f);
        }

        [Fact]
        public void Launcher_FarPlayer_RandomLobsWithinSpeedRanges()
        {
            var launcher = new VolcanoLauncher(Layout, seed: 2026);
            List<Projectile> bombs = Collect(launcher, FarPlayer, steps: 1000);

            Assert.NotEmpty(bombs);
            foreach (Projectile bomb in bombs)
            {
                Assert.Equal(ProjectileKind.LavaBomb, bomb.Kind);
                float side = MathF.Sqrt(bomb.Velocity.X * bomb.Velocity.X + bomb.Velocity.Z * bomb.Velocity.Z);

                if (StartsAt(bomb, CraterPoints()))
                {
                    Assert.InRange(bomb.Velocity.Y, VolcanoLauncher.MinUpSpeed - Tolerance, VolcanoLauncher.MaxUpSpeed + Tolerance);
                    Assert.InRange(side, VolcanoLauncher.MinSideSpeed - Tolerance, VolcanoLauncher.MaxSideSpeed + Tolerance);
                }
                else
                {
                    Assert.True(StartsAt(bomb, PoolPoints()), $"bomb starts at {bomb.Position}");
                    Assert.InRange(bomb.Velocity.Y, VolcanoLauncher.PoolMinUpSpeed - Tolerance, VolcanoLauncher.PoolMaxUpSpeed + Tolerance);
                    Assert.InRange(side, VolcanoLauncher.PoolMinSideSpeed - Tolerance, VolcanoLauncher.PoolMaxSideSpeed + Tolerance);
                }
            }
        }

        [Fact]
        public void Launcher_NearPlayer_BombsLandAtPlayer()
        {
            // a (0, 10, 0) ponttol tobb kilovo is AimRange-en belul van (pl. negy lavafolt es egy krater)
            var player = new Vector3D<float>(0f, 10f, 0f);
            var launcher = new VolcanoLauncher(Layout, seed: 2026);

            List<Projectile> aimed = Collect(launcher, player, steps: 1000)
                .Where(b => (b.Position - player).Length <= VolcanoLauncher.AimRange)
                .ToList();
            Assert.NotEmpty(aimed);

            foreach (Projectile bomb in aimed)
            {
                // AimFlightTime (3 s) mulva a bomba a jatekosnal van (a szorason es a lepeskoz hibajan belul)
                for (int i = 0; i < 300; i++)
                    bomb.Update(0.01f, Layout);

                float miss = (bomb.Position - player).Length;
                Assert.True(miss <= VolcanoLauncher.AimScatter + 1f, $"bomb missed by {miss}");
            }
        }
    }
}
