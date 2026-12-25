using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    internal enum ProjectileKind
    {
        Fireball,   // a jatekos tuzlabdaja: egyenesen repul
        LavaBomb,   // a vulkan bombaja: ivben esik (gravitacio)
        EnemyFireball, // az ellenseges sarkany tuzlabdaja: egyenesen repul, lassabb, a jatekost sebzi
    }

    /// <summary>
    /// Egy repulo lovedek. Feligimplicit Euler-lepessel mozog (elobb a sebesseg valtozik a gravitaciotol,
    /// aztan a hely az uj sebesseggel). Elpusztul, ha lejar az elettartama vagy a talajba csapodik.
    /// </summary>
    internal sealed class Projectile(ProjectileKind kind, Vector3D<float> position, Vector3D<float> velocity)
    {
        public const float FireballSpeed = 45f;
        public const float FireballLifetime = 2f;
        public const float FireballSpawnDistance = 3f;   // ennyivel a sarkany elott indul (a fejenel)
        public const float BombGravity = 20f;
        public const float BombLifetime = 10f;
        public const float EnemyFireballSpeed = 30f;      // lassabb a jatekos tuzlabdajanal: ki lehet terni elole
        public const float EnemyFireballLifetime = 3f;

        public ProjectileKind Kind { get; } = kind;

        public Vector3D<float> Position { get; private set; } = position;

        public Vector3D<float> Velocity { get; private set; } = velocity;

        public float Age { get; private set; }

        /// <summary>A talalatkor a CombatSystem allitja hamisra.</summary>
        public bool IsAlive { get; set; } = true;

        /// <summary>A lavabomba nagyobb (konnyebben talal), a tuzlabdak kisebbek.</summary>
        public float Radius => Kind == ProjectileKind.LavaBomb ? 2.5f : 1.5f;

        /// <summary>Tuzlabda a lovo sarkany feje elott, a nezesi iranyaba.</summary>
        public static Projectile Fireball(Transform shooter)
        {
            Vector3D<float> forward = shooter.Forward;
            return new Projectile(ProjectileKind.Fireball,
                shooter.Position + forward * FireballSpawnDistance,
                forward * FireballSpeed);
        }

        private float Gravity => Kind == ProjectileKind.LavaBomb ? BombGravity : 0f;

        private float Lifetime => Kind switch
        {
            ProjectileKind.Fireball => FireballLifetime,
            ProjectileKind.EnemyFireball => EnemyFireballLifetime,
            _ => BombLifetime,
        };

        public void Update(float dt, WorldLayout layout)
        {
            if (!IsAlive)
                return;

            // feligimplicit Euler: elobb a sebesseg (gravitacio), aztan a hely az UJ sebesseggel
            Velocity = new Vector3D<float>(Velocity.X, Velocity.Y - Gravity * dt, Velocity.Z);
            Position += Velocity * dt;
            Age += dt;

            // lejart, vagy a talajba / egy vulkan oldalaba csapodott
            if (Age > Lifetime || Position.Y < layout.GroundHeightAt(Position.X, Position.Z))
                IsAlive = false;
        }
    }
}
