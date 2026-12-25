using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// A harc szabalyai: a talalatok feloldasa (tuzlabda, lavabomba, utkozes) es a tuzokadas.
    /// Itt van az NPC-NPC interakcio is: a vulkan lavabombaja kiuti az ellenseges sarkanyt.
    /// </summary>
    internal static class CombatSystem
    {
        public const float LavaBombDamage = 25f;
        public const float ContactDamage = 20f;
        public const float EnemyRadius = 2.5f;
        public const float EnemyFireballDamage = 15f;

        /// <summary>Tuzlabda a sarkany feje elott, ha van energia (egy energiaba kerul).</summary>
        public static bool TryBreatheFire(Transform dragon, GameState state, List<Projectile> projectiles)
        {
            if (!state.TryUseEnergy())
                return false;

            projectiles.Add(Projectile.Fireball(dragon));
            return true;
        }

        /// <summary>
        /// Egy kepkocka talalatai, sorrendben: tuzlabda-ellenseg, bomba-jatekos, bomba-ellenseg,
        /// ellenseg-jatekos; vegul a halott lovedekek eltavolitasa. Ha a jatek nem fut, csak a takaritas.
        /// </summary>
        public static void Resolve(Vector3D<float> playerPosition, IReadOnlyList<EnemyDragon> enemies,
            List<Projectile> projectiles, GameState state)
        {
            if (state.Status == GameStatus.Playing)
            {
                foreach (Projectile projectile in projectiles)
                {
                    if (!projectile.IsAlive)
                        continue;

                    if (projectile.Kind == ProjectileKind.Fireball)
                    {
                        // 1. tuzlabda -> ellenseg
                        if (StunFirstEnemyHit(projectile, enemies))
                            projectile.IsAlive = false;
                    }
                    else if (projectile.Kind == ProjectileKind.EnemyFireball)
                    {
                        // 1b. ellenseges tuzlabda -> jatekos (a tobbi ellenseget nem talalja el)
                        if (Collision.SpheresOverlap(projectile.Position, projectile.Radius, playerPosition, PickupSystem.DragonRadius))
                        {
                            state.TakeDamage(EnemyFireballDamage);
                            projectile.IsAlive = false;
                        }
                    }
                    else
                    {
                        // 2. lavabomba -> jatekos
                        if (Collision.SpheresOverlap(projectile.Position, projectile.Radius, playerPosition, PickupSystem.DragonRadius))
                        {
                            state.TakeDamage(LavaBombDamage);
                            projectile.IsAlive = false;
                        }
                        // 3. lavabomba -> ellenseg (NPC-NPC)
                        else if (StunFirstEnemyHit(projectile, enemies))
                        {
                            projectile.IsAlive = false;
                        }
                    }
                }

                // 4. ellenseg -> jatekos (a TryHit cooldownja miatt nem minden kepkockaban)
                foreach (EnemyDragon enemy in enemies)
                {
                    if (enemy.CanHurt
                        && Collision.SpheresOverlap(enemy.Transform.Position, EnemyRadius, playerPosition, PickupSystem.DragonRadius)
                        && enemy.TryHit())
                    {
                        state.TakeDamage(ContactDamage);
                    }
                }
            }

            // 5. takaritas: a halott lovedekek ne gyuljenek a listaban
            projectiles.RemoveAll(p => !p.IsAlive);
        }

        /// <summary>Az elso eltalalt, meg nem kiutott ellenseget kiuti; igaz, ha volt ilyen.</summary>
        private static bool StunFirstEnemyHit(Projectile projectile, IReadOnlyList<EnemyDragon> enemies)
        {
            foreach (EnemyDragon enemy in enemies)
            {
                if (enemy.State == EnemyState.Stunned)
                    continue;

                if (Collision.SpheresOverlap(projectile.Position, projectile.Radius, enemy.Transform.Position, EnemyRadius))
                {
                    enemy.Stun();
                    return true;
                }
            }

            return false;
        }
    }
}
