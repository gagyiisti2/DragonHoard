using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class EnemyDragonTests
    {
        private const float Epsilon = 1e-3f;

        private static readonly Vector3D<float> Home = new(0f, 20f, 0f);
        private static readonly Vector3D<float> FarPlayer = new(500f, 20f, 500f);

        private static float HorizontalDistance(Vector3D<float> a, Vector3D<float> b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        private static void AssertOnPatrolCircle(EnemyDragon enemy)
        {
            Vector3D<float> p = enemy.Transform.Position;
            Assert.True(MathF.Abs(HorizontalDistance(p, Home) - EnemyDragon.PatrolRadius) < Epsilon, $"position {p}");
            Assert.True(MathF.Abs(p.Y - Home.Y) < Epsilon, $"position {p}");
        }

        private static void Run(EnemyDragon enemy, Vector3D<float> player, int steps, float dt = 0.1f)
        {
            for (int i = 0; i < steps; i++)
                enemy.Update(dt, player);
        }

        [Fact]
        public void Patrol_StaysOnCircleAtHomeAltitude()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);

            for (int i = 0; i < 100; i++)
            {
                enemy.Update(0.1f, FarPlayer);
                Assert.Equal(EnemyState.Patrol, enemy.State);
                AssertOnPatrolCircle(enemy);
            }
        }

        [Fact]
        public void Patrol_MovesAlongCircle()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);

            Run(enemy, FarPlayer, steps: 10);

            // 1 s alatt a szog PatrolSpeed / PatrolRadius = 8/12 radiannal no
            float angle = EnemyDragon.PatrolSpeed / EnemyDragon.PatrolRadius;
            var expected = Home + new Vector3D<float>(12f * MathF.Sin(angle), 0f, 12f * MathF.Cos(angle));
            Assert.True((expected - enemy.Transform.Position).Length < Epsilon, $"expected {expected}, actual {enemy.Transform.Position}");
        }

        [Fact]
        public void Patrol_FacesDirectionOfTravel()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            enemy.Update(0.1f, FarPlayer);
            Vector3D<float> before = enemy.Transform.Position;

            enemy.Update(0.01f, FarPlayer);
            Vector3D<float> travel = Vector3D.Normalize(enemy.Transform.Position - before);

            Assert.True((travel - enemy.Transform.Forward).Length < 0.05f, $"travel {travel}, forward {enemy.Transform.Forward}");
        }

        [Fact]
        public void NearPlayer_StartsChasing_AndCloses()
        {
            // a sarkany a (0, 20, 12) pontbol indul, a jatekos 8 egysegre van tole
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            var player = new Vector3D<float>(0f, 20f, 20f);

            enemy.Update(0.5f, player);

            Assert.Equal(EnemyState.Chase, enemy.State);
            // 14 egyseg/s * 0.5 s = 7 egyseggel kozelebb: 8 -> 1
            Assert.True(MathF.Abs((player - enemy.Transform.Position).Length - 1f) < Epsilon);
        }

        [Fact]
        public void PlayerLeavesLeash_ReturnsToPatrol()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            enemy.Update(0.1f, new Vector3D<float>(0f, 20f, 20f));
            Assert.Equal(EnemyState.Chase, enemy.State);

            // a jatekos 200 egysegre van a Home-tol: messzebb, mint a LeashRange
            var escaped = new Vector3D<float>(200f, 20f, 0f);
            enemy.Update(0.1f, escaped);
            Assert.Equal(EnemyState.Returning, enemy.State);

            Run(enemy, escaped, steps: 200);
            Assert.Equal(EnemyState.Patrol, enemy.State);
            AssertOnPatrolCircle(enemy);
        }

        [Fact]
        public void Stun_StopsMovementAndHarm()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            Vector3D<float> before = enemy.Transform.Position;

            enemy.Stun();
            enemy.Update(1f, FarPlayer);

            Assert.Equal(EnemyState.Stunned, enemy.State);
            Assert.Equal(before, enemy.Transform.Position);
            Assert.False(enemy.CanHurt);
        }

        [Fact]
        public void Stun_WearsOffAfterDuration()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            enemy.Stun();

            Run(enemy, FarPlayer, steps: 61);

            Assert.NotEqual(EnemyState.Stunned, enemy.State);
            Assert.Equal(0f, enemy.Transform.Roll);
        }

        [Fact]
        public void TryShoot_OnlyWhileChasingInRange()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            Assert.Null(enemy.TryShoot(FarPlayer)); // korozik, nem lo

            // a jatekos 28 egysegre: eszreveszi (35) es lotavon belul van (30)
            var player = new Vector3D<float>(0f, 20f, 40f);
            enemy.Update(0.1f, player);
            Assert.Equal(EnemyState.Chase, enemy.State);
            Assert.Null(enemy.TryShoot(player)); // az elso loves elott var

            Run(enemy, player, steps: 11);
            Projectile? shot = enemy.TryShoot(player);

            Assert.NotNull(shot);
            Assert.Equal(ProjectileKind.EnemyFireball, shot!.Kind);
            Vector3D<float> expectedDirection = Vector3D.Normalize(player - enemy.Transform.Position);
            Assert.True((Vector3D.Normalize(shot.Velocity) - expectedDirection).Length < 0.01f);
            Assert.True(MathF.Abs(shot.Velocity.Length - Projectile.EnemyFireballSpeed) < Epsilon);
        }

        [Fact]
        public void TryShoot_RespectsCooldown()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);
            var player = new Vector3D<float>(0f, 20f, 30f);
            enemy.Update(0.1f, player);
            Run(enemy, player, steps: 11);
            Assert.NotNull(enemy.TryShoot(player));

            Assert.Null(enemy.TryShoot(player));

            Run(enemy, player, steps: 26);
            Assert.NotNull(enemy.TryShoot(player));
        }

        [Fact]
        public void TryHit_RespectsCooldown()
        {
            var enemy = new EnemyDragon(Home, startAngle: 0f);

            Assert.True(enemy.TryHit());
            Assert.False(enemy.TryHit());

            Run(enemy, FarPlayer, steps: 16);
            Assert.True(enemy.TryHit());
        }
    }
}
