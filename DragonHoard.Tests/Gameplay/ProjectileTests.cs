using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class ProjectileTests
    {
        private const float Epsilon = 1e-3f;

        private static readonly WorldLayout Layout = WorldLayout.Create(2026);

        private static void AssertClose(Vector3D<float> expected, Vector3D<float> actual) =>
            Assert.True((expected - actual).Length < Epsilon, $"expected {expected}, actual {actual}");

        [Fact]
        public void Fireball_SpawnsAheadAndFliesStraight()
        {
            var shooter = new Transform { Position = new(0f, 10f, 0f) };

            Projectile fireball = Projectile.Fireball(shooter);
            Assert.Equal(ProjectileKind.Fireball, fireball.Kind);
            AssertClose(new(0f, 10f, 3f), fireball.Position);

            // 45 egyseg/s * 0.5 s = 22.5 egyseg elore, gravitacio nelkul
            fireball.Update(0.5f, Layout);
            AssertClose(new(0f, 10f, 25.5f), fireball.Position);
            Assert.True(fireball.IsAlive);
        }

        [Fact]
        public void Fireball_ExpiresAfterLifetime()
        {
            Projectile fireball = Projectile.Fireball(new Transform { Position = new(0f, 10f, 0f) });

            for (int i = 0; i < 21; i++)
                fireball.Update(0.1f, Layout);

            Assert.False(fireball.IsAlive);
        }

        [Fact]
        public void EnemyFireball_FliesStraightAndExpiresAfterThreeSeconds()
        {
            var fireball = new Projectile(ProjectileKind.EnemyFireball, new(0f, 10f, 0f), new(0f, 0f, 30f));

            fireball.Update(0.5f, Layout);
            AssertClose(new(0f, 10f, 15f), fireball.Position);
            Assert.True(fireball.IsAlive);

            for (int i = 0; i < 26; i++)
                fireball.Update(0.1f, Layout);
            Assert.False(fireball.IsAlive);
        }

        [Fact]
        public void LavaBomb_IsBiggerThanFireballs()
        {
            var bomb = new Projectile(ProjectileKind.LavaBomb, Vector3D<float>.Zero, Vector3D<float>.Zero);
            var fireball = new Projectile(ProjectileKind.Fireball, Vector3D<float>.Zero, Vector3D<float>.Zero);

            Assert.Equal(2.5f, bomb.Radius);
            Assert.Equal(1.5f, fireball.Radius);
        }

        [Fact]
        public void LavaBomb_FallsUnderGravity()
        {
            var bomb = new Projectile(ProjectileKind.LavaBomb, new(0f, 50f, 0f), new(0f, 30f, 0f));

            // feligimplicit Euler: v = 30 - 20 * 1 = 10, utana y = 50 + 10 * 1 = 60
            bomb.Update(1f, Layout);

            Assert.True(MathF.Abs(bomb.Velocity.Y - 10f) < Epsilon);
            Assert.True(MathF.Abs(bomb.Position.Y - 60f) < Epsilon);
            Assert.True(bomb.IsAlive);
        }

        [Fact]
        public void LavaBomb_DiesWhenHittingGround()
        {
            var bomb = new Projectile(ProjectileKind.LavaBomb, new(0f, 1f, 0f), new(0f, -10f, 0f));

            bomb.Update(0.2f, Layout);

            Assert.False(bomb.IsAlive);
        }
    }
}
