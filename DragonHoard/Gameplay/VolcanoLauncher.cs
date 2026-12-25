using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// A lavabombak kilovoi: a vulkanok kraterei es a lavafoltok (gejzirek). Mindegyiknek sajat idozitoje van;
    /// lejartakor bombat lo ki. Ha a jatekos kozel van (AimRange), a bomba kiszamolt ivvel oda repul, ahol
    /// a jatekos eppen van (AimFlightTime alatt, kis szorassal); kulonben veletlen iranyba repul.
    /// A seed miatt ugyanugy viselkedik minden jatekban.
    /// </summary>
    internal sealed class VolcanoLauncher
    {
        // vulkan: ritkabban, nagy ivben
        public const float MinInterval = 3f;
        public const float MaxInterval = 6f;
        public const float MinUpSpeed = 28f;
        public const float MaxUpSpeed = 36f;
        public const float MinSideSpeed = 8f;
        public const float MaxSideSpeed = 18f;

        // lavafolt (gejzir): kisebb ivben
        public const float PoolMinInterval = 4f;
        public const float PoolMaxInterval = 8f;
        public const float PoolMinUpSpeed = 16f;
        public const float PoolMaxUpSpeed = 22f;
        public const float PoolMinSideSpeed = 2f;
        public const float PoolMaxSideSpeed = 6f;

        // celzas a jatekosra
        public const float AimRange = 120f;
        public const float AimFlightTime = 3f;
        public const float AimScatter = 4f;

        /// <summary>Egy kilovo: a kilovesi pont, es hogy kraterrol vagy lavafoltrol van-e szo.</summary>
        private readonly record struct LaunchSource(Vector3D<float> Point, bool IsCrater);

        private readonly int seed;
        private readonly LaunchSource[] sources;
        private readonly float[] timers;   // kilovonkent: mennyi ido van meg a kovetkezo lovesig
        private Random random = null!;

        public VolcanoLauncher(WorldLayout layout, int seed)
        {
            this.seed = seed;

            // a bomba 1 egyseggel a lavafelszin felett indul, hogy ne "csapodjon be" azonnal
            sources = layout.Volcanoes
                .Select(v => new LaunchSource(v.Position + new Vector3D<float>(0f, v.Height + 1f, 0f), IsCrater: true))
                .Concat(layout.LavaPools.Select(p => new LaunchSource(p.Center + new Vector3D<float>(0f, 1f, 0f), IsCrater: false)))
                .ToArray();
            LaunchPoints = sources.Select(s => s.Point).ToList();

            timers = new float[sources.Length];
            Reset();
        }

        /// <summary>A kilovesi pontok: elobb a kraterek (a lavafelszin felett 1-gyel), utana a lavafoltok.</summary>
        public IReadOnlyList<Vector3D<float>> LaunchPoints { get; }

        /// <summary>Az ebben a lepesben kilott uj bombak.</summary>
        public List<Projectile> Update(float dt, Vector3D<float> playerPosition)
        {
            var fired = new List<Projectile>();

            for (int i = 0; i < sources.Length; i++)
            {
                timers[i] -= dt;
                if (timers[i] > 0f)
                    continue;

                fired.Add(Launch(sources[i], playerPosition));
                // hozzaadjuk (nem felulirjuk), igy a lepeskoz "maradeka" nem vesz el
                timers[i] += NextInterval(sources[i]);
            }

            return fired;
        }

        /// <summary>Uj jatek: ujra a seed elejerol, friss idozitokkel.</summary>
        public void Reset()
        {
            random = new Random(seed);
            for (int i = 0; i < sources.Length; i++)
                timers[i] = NextInterval(sources[i]);
        }

        private float NextInterval(LaunchSource source) =>
            source.IsCrater ? Between(MinInterval, MaxInterval) : Between(PoolMinInterval, PoolMaxInterval);

        private Projectile Launch(LaunchSource source, Vector3D<float> playerPosition)
        {
            bool playerInRange = (playerPosition - source.Point).Length <= AimRange;
            Vector3D<float> velocity = playerInRange
                ? AimedVelocity(source.Point, playerPosition)
                : LobVelocity(source.IsCrater);

            return new Projectile(ProjectileKind.LavaBomb, source.Point, velocity);
        }

        /// <summary>
        /// Olyan kezdosebesseg, amellyel a bomba AimFlightTime mulva a cel (a jatekos + szoras) pontban van:
        /// vizszintesen nincs gyorsulas, igy v = tavolsag / T; fuggolegesen a gravitacio miatt meg
        /// g*T/2-vel feljebb kell loni (y(T) = y0 + vy*T - g*T^2/2 = cel.y).
        /// </summary>
        private Vector3D<float> AimedVelocity(Vector3D<float> start, Vector3D<float> playerPosition)
        {
            // egyenletes szoras egy AimScatter sugaru vizszintes korlapon (a gyok miatt nem surusodik kozepen)
            float angle = Between(0f, 2f * MathF.PI);
            float scatter = AimScatter * MathF.Sqrt((float)random.NextDouble());
            Vector3D<float> target = playerPosition + new Vector3D<float>(scatter * MathF.Sin(angle), 0f, scatter * MathF.Cos(angle));

            Vector3D<float> velocity = (target - start) * (1f / AimFlightTime);
            return velocity + new Vector3D<float>(0f, Projectile.BombGravity * AimFlightTime / 2f, 0f);
        }

        /// <summary>Veletlen iranyu iv: a kraterbol nagy, a lavafoltbol kisebb sebesseggel.</summary>
        private Vector3D<float> LobVelocity(bool fromCrater)
        {
            float angle = Between(0f, 2f * MathF.PI);
            float side = fromCrater ? Between(MinSideSpeed, MaxSideSpeed) : Between(PoolMinSideSpeed, PoolMaxSideSpeed);
            float up = fromCrater ? Between(MinUpSpeed, MaxUpSpeed) : Between(PoolMinUpSpeed, PoolMaxUpSpeed);

            return new Vector3D<float>(side * MathF.Sin(angle), up, side * MathF.Cos(angle));
        }

        private float Between(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
