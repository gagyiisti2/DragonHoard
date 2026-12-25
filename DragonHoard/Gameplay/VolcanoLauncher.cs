using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// A vulkanok kilovoi: vulkanonkent egy idozito, amely lejartakor lavabombat lo ki a kraterbol
    /// veletlen iranyba, majd uj veletlen idozitest kap. A seed miatt ugyanugy viselkedik minden jatekban.
    /// </summary>
    internal sealed class VolcanoLauncher
    {
        public const float MinInterval = 3f;
        public const float MaxInterval = 6f;
        public const float MinUpSpeed = 28f;
        public const float MaxUpSpeed = 36f;
        public const float MinSideSpeed = 8f;
        public const float MaxSideSpeed = 18f;

        private readonly WorldLayout layout;
        private readonly int seed;
        private readonly float[] timers;   // vulkanonkent: mennyi ido van meg a kovetkezo lovesig
        private Random random = null!;

        public VolcanoLauncher(WorldLayout layout, int seed)
        {
            this.layout = layout;
            this.seed = seed;
            timers = new float[layout.Volcanoes.Count];
            Reset();
        }

        /// <summary>Az ebben a lepesben kilott uj bombak.</summary>
        public List<Projectile> Update(float dt)
        {
            var fired = new List<Projectile>();

            for (int i = 0; i < timers.Length; i++)
            {
                timers[i] -= dt;
                if (timers[i] > 0f)
                    continue;

                fired.Add(Launch(layout.Volcanoes[i]));
                // hozzaadjuk (nem felulirjuk), igy a lepeskoz "maradeka" nem vesz el
                timers[i] += NextInterval();
            }

            return fired;
        }

        /// <summary>Uj jatek: ujra a seed elejerol, friss idozitokkel.</summary>
        public void Reset()
        {
            random = new Random(seed);
            for (int i = 0; i < timers.Length; i++)
                timers[i] = NextInterval();
        }

        private float NextInterval() => Between(MinInterval, MaxInterval);

        /// <summary>Bomba a kraterbol (1 egyseggel a lavafelszin felett), veletlen vizszintes iranyba.</summary>
        private Projectile Launch(VolcanoSite volcano)
        {
            float angle = Between(0f, 2f * MathF.PI);
            float sideSpeed = Between(MinSideSpeed, MaxSideSpeed);
            float upSpeed = Between(MinUpSpeed, MaxUpSpeed);

            var start = volcano.Position + new Vector3D<float>(0f, volcano.Height + 1f, 0f);
            var velocity = new Vector3D<float>(sideSpeed * MathF.Sin(angle), upSpeed, sideSpeed * MathF.Cos(angle));
            return new Projectile(ProjectileKind.LavaBomb, start, velocity);
        }

        private float Between(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
