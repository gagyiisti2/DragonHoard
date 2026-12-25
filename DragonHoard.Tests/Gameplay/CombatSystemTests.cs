using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class CombatSystemTests
    {
        private static readonly Vector3D<float> FarPlayer = new(100f, 20f, 100f);

        // a (0, 20, 0) korul korozo ellenseg a (0, 20, 12) pontbol indul
        private static EnemyDragon NewEnemy() => new(new Vector3D<float>(0f, 20f, 0f), startAngle: 0f);

        private static Projectile At(ProjectileKind kind, Vector3D<float> position) =>
            new(kind, position, Vector3D<float>.Zero);

        [Fact]
        public void Fireball_HitsEnemy_StunsAndDisappears()
        {
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            var projectiles = new List<Projectile> { At(ProjectileKind.Fireball, enemy.Transform.Position) };

            CombatSystem.Resolve(FarPlayer, new[] { enemy }, projectiles, state);

            Assert.Equal(EnemyState.Stunned, enemy.State);
            Assert.Empty(projectiles);
        }

        [Fact]
        public void Fireball_PassesThroughStunnedEnemy()
        {
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            enemy.Stun();
            var projectiles = new List<Projectile> { At(ProjectileKind.Fireball, enemy.Transform.Position) };

            CombatSystem.Resolve(FarPlayer, new[] { enemy }, projectiles, state);

            Assert.Single(projectiles);
        }

        [Fact]
        public void LavaBomb_HitsPlayer_Damages()
        {
            var state = new GameState();
            var projectiles = new List<Projectile> { At(ProjectileKind.LavaBomb, FarPlayer) };

            CombatSystem.Resolve(FarPlayer, Array.Empty<EnemyDragon>(), projectiles, state);

            Assert.Equal(75f, state.Health);
            Assert.Empty(projectiles);
        }

        [Fact]
        public void LavaBomb_HitsEnemy_Stuns()
        {
            // NPC-NPC: a vulkan bombaja az ellenseges sarkanyt is eltalalja
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            var projectiles = new List<Projectile> { At(ProjectileKind.LavaBomb, enemy.Transform.Position) };

            CombatSystem.Resolve(FarPlayer, new[] { enemy }, projectiles, state);

            Assert.Equal(EnemyState.Stunned, enemy.State);
            Assert.Equal(GameState.MaxHealth, state.Health);
            Assert.Empty(projectiles);
        }

        [Fact]
        public void EnemyFireball_HitsPlayer_Damages()
        {
            var state = new GameState();
            var projectiles = new List<Projectile> { At(ProjectileKind.EnemyFireball, FarPlayer) };

            CombatSystem.Resolve(FarPlayer, Array.Empty<EnemyDragon>(), projectiles, state);

            Assert.Equal(85f, state.Health);
            Assert.Empty(projectiles);
        }

        [Fact]
        public void EnemyFireball_PassesThroughEnemies()
        {
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            var projectiles = new List<Projectile> { At(ProjectileKind.EnemyFireball, enemy.Transform.Position) };

            CombatSystem.Resolve(FarPlayer, new[] { enemy }, projectiles, state);

            Assert.Equal(EnemyState.Patrol, enemy.State);
            Assert.Single(projectiles);
        }

        [Fact]
        public void EnemyContact_DamagesOncePerCooldown()
        {
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            Vector3D<float> player = enemy.Transform.Position;
            var projectiles = new List<Projectile>();

            CombatSystem.Resolve(player, new[] { enemy }, projectiles, state);
            CombatSystem.Resolve(player, new[] { enemy }, projectiles, state);

            Assert.Equal(80f, state.Health);
        }

        [Fact]
        public void StunnedEnemy_DoesNotHurt()
        {
            var state = new GameState();
            EnemyDragon enemy = NewEnemy();
            enemy.Stun();

            CombatSystem.Resolve(enemy.Transform.Position, new[] { enemy }, new List<Projectile>(), state);

            Assert.Equal(GameState.MaxHealth, state.Health);
        }

        [Fact]
        public void DeadProjectiles_AreRemoved()
        {
            var state = new GameState();
            Projectile dead = At(ProjectileKind.Fireball, new Vector3D<float>(-100f, 20f, -100f));
            dead.IsAlive = false;
            var projectiles = new List<Projectile> { dead };

            CombatSystem.Resolve(FarPlayer, Array.Empty<EnemyDragon>(), projectiles, state);

            Assert.Empty(projectiles);
        }

        [Fact]
        public void BreatheFire_UsesEnergy()
        {
            var state = new GameState();
            var dragon = new Transform { Position = new(0f, 10f, 0f) };
            var projectiles = new List<Projectile>();

            Assert.False(CombatSystem.TryBreatheFire(dragon, state, projectiles));
            Assert.Empty(projectiles);

            state.CollectEnergy();
            Assert.True(CombatSystem.TryBreatheFire(dragon, state, projectiles));
            Assert.Single(projectiles);
            Assert.Equal(ProjectileKind.Fireball, projectiles[0].Kind);
            Assert.Equal(0, state.Energy);
        }
    }
}
