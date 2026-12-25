using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    internal enum EnemyState
    {
        Patrol,     // korozik az orzott hely korul
        Chase,      // uldozi a jatekost
        Returning,  // visszarepul a korpalyajara
        Stunned,    // kiutve: helyben porog, nem sebez
    }

    /// <summary>
    /// Orzo sarkany: egy hely (egy aranyerme) korul korozik; ha a jatekos kozel jon, uldozobe veszi,
    /// de csak egy "porazon" belul (LeashRange a Home-tol), utana visszater. Talalat utan egy ideig kiutve.
    /// Tisztan szamolo kod (GL nelkul), tesztelheto.
    /// </summary>
    internal sealed class EnemyDragon
    {
        public const float PatrolRadius = 12f;
        public const float PatrolSpeed = 8f;        // egyseg / s a korpalyan
        public const float DetectRange = 35f;       // ennyire eszreveszi a jatekost
        public const float LeashRange = 70f;        // a jatekos legfeljebb ennyire lehet a Home-tol, hogy uldozze
        public const float ChaseSpeed = 14f;        // lassabb a jatekos max. sebessegenel: gyorsitassal le lehet razni
        public const float ReturnSpeed = 12f;
        public const float StunDuration = 6f;
        public const float HitCooldown = 1.5f;      // ket sebzes kozti minimalis ido
        public const float MaxPitch = MathF.PI / 3f;
        public const float StunSpinRate = 6f;       // rad / s porges kiutve
        public const float Scale = 0.8f;            // kicsit kisebb a jatekos sarkanyanal
        public const float ShootRange = 30f;        // ennyire a jatekostol mar tuzet okad
        public const float ShootCooldown = 2.5f;    // ket loves kozti ido
        public const float FirstShotDelay = 1f;     // az uldozes kezdete utan ennyit var az elso lovessel
        public const float ShotSpawnDistance = 2f;  // a tuzlabda ennyivel a sarkany elott indul

        private const float ArriveDistance = 0.5f;  // ennyire a korpalyatol mar "visszaert"

        private readonly float startAngle;
        private float patrolAngle;
        private float stunTimer;
        private float hitCooldown;
        private float shootCooldown;

        public EnemyDragon(Vector3D<float> home, float startAngle)
        {
            Home = home;
            this.startAngle = startAngle;
            Reset();
        }

        public Vector3D<float> Home { get; }

        public Transform Transform { get; } = new() { Scale = Scale };

        public EnemyState State { get; private set; }

        public bool CanHurt => State != EnemyState.Stunned && hitCooldown <= 0f;

        /// <summary>Elobb az allapotvaltasok, aztan a mozgas az (uj) allapot szerint.</summary>
        public void Update(float dt, Vector3D<float> playerPosition)
        {
            hitCooldown = MathF.Max(0f, hitCooldown - dt);
            shootCooldown = MathF.Max(0f, shootCooldown - dt);

            UpdateState(dt, playerPosition);

            switch (State)
            {
                case EnemyState.Patrol:
                    patrolAngle += PatrolSpeed / PatrolRadius * dt;
                    PlaceOnPatrolCircle();
                    break;

                case EnemyState.Chase:
                    MoveToward(playerPosition, ChaseSpeed * dt);
                    break;

                case EnemyState.Returning:
                    Vector3D<float> target = PatrolPoint(patrolAngle);
                    if ((target - Transform.Position).Length < ArriveDistance)
                    {
                        State = EnemyState.Patrol;
                        PlaceOnPatrolCircle();
                    }
                    else
                    {
                        MoveToward(target, ReturnSpeed * dt);
                    }
                    break;

                case EnemyState.Stunned:
                    Transform.Roll += StunSpinRate * dt;
                    break;
            }
        }

        /// <summary>Kiutes (tuzlabda vagy lavabomba); mar kiutott sarkanyon nem csinal semmit.</summary>
        public void Stun()
        {
            if (State == EnemyState.Stunned)
                return;

            State = EnemyState.Stunned;
            stunTimer = StunDuration;
        }

        /// <summary>Ha sebezhet, elinditja a cooldownt es true; kulonben false.</summary>
        public bool TryHit()
        {
            if (!CanHurt)
                return false;

            hitCooldown = HitCooldown;
            return true;
        }

        /// <summary>
        /// Tuzlabda a jatekos fele, ha uldoz, eleg kozel van, es lejart a cooldown; kulonben null.
        /// Ha a jatekos pontosan a helyen van (nincs irany), a sajat elore iranyaba lo.
        /// </summary>
        public Projectile? TryShoot(Vector3D<float> playerPosition)
        {
            if (State != EnemyState.Chase || shootCooldown > 0f)
                return null;

            Vector3D<float> toPlayer = playerPosition - Transform.Position;
            float distance = toPlayer.Length;
            if (distance > ShootRange)
                return null;

            Vector3D<float> direction = distance > 0.01f ? toPlayer * (1f / distance) : Transform.Forward;
            shootCooldown = ShootCooldown;

            return new Projectile(ProjectileKind.EnemyFireball,
                Transform.Position + direction * ShotSpawnDistance,
                direction * Projectile.EnemyFireballSpeed);
        }

        /// <summary>Vissza a korpalya kezdopontjara, Patrol allapotba.</summary>
        public void Reset()
        {
            State = EnemyState.Patrol;
            patrolAngle = startAngle;
            stunTimer = 0f;
            hitCooldown = 0f;
            shootCooldown = 0f;
            Transform.Roll = 0f;
            PlaceOnPatrolCircle();
        }

        /// <summary>Az allapotvaltasok szabalyai (a mozgas elott futnak).</summary>
        private void UpdateState(float dt, Vector3D<float> playerPosition)
        {
            switch (State)
            {
                case EnemyState.Stunned:
                    stunTimer -= dt;
                    if (stunTimer <= 0f)
                    {
                        State = EnemyState.Returning;
                        Transform.Roll = 0f;
                    }
                    break;

                case EnemyState.Chase:
                    // a jatekos elhagyta a porazt: feladja az uldozest
                    if ((playerPosition - Home).Length > LeashRange)
                        State = EnemyState.Returning;
                    break;

                default: // Patrol es Returning: eszreveszi-e a jatekost
                    bool playerNear = (playerPosition - Transform.Position).Length <= DetectRange;
                    bool playerInTerritory = (playerPosition - Home).Length <= LeashRange;
                    if (playerNear && playerInTerritory)
                    {
                        State = EnemyState.Chase;
                        // ne lojon azonnal, ahogy eszrevesz: legyen ido reagalni
                        shootCooldown = FirstShotDelay;
                    }
                    break;
            }
        }

        private Vector3D<float> PatrolPoint(float angle) =>
            Home + new Vector3D<float>(PatrolRadius * MathF.Sin(angle), 0f, PatrolRadius * MathF.Cos(angle));

        /// <summary>A korpalya aktualis pontjara teszi, es a menetiranyba (az erinto iranyaba) forditja.</summary>
        private void PlaceOnPatrolCircle()
        {
            Transform.Position = PatrolPoint(patrolAngle);

            // a (sin a, cos a) kor erintoje a novekvo szog iranyaba: (cos a, -sin a)
            Transform.Yaw = MathF.Atan2(MathF.Cos(patrolAngle), -MathF.Sin(patrolAngle));
            Transform.Pitch = 0f;
        }

        /// <summary>A cel fele mozdul legfeljebb maxStep-pel (nem lendul tul), es arra fordul.</summary>
        private void MoveToward(Vector3D<float> target, float maxStep)
        {
            Vector3D<float> toTarget = target - Transform.Position;
            float distance = toTarget.Length;
            if (distance < 1e-5f)
                return;

            Vector3D<float> direction = toTarget * (1f / distance);
            Transform.Position += direction * MathF.Min(maxStep, distance);

            // a Transform.Forward kepletenek megforditasa: yaw a vizszintes iranybol, pitch a fuggolegesbol
            Transform.Yaw = MathF.Atan2(direction.X, direction.Z);
            Transform.Pitch = Math.Clamp(MathF.Asin(Math.Clamp(direction.Y, -1f, 1f)), -MaxPitch, MaxPitch);
        }
    }
}
