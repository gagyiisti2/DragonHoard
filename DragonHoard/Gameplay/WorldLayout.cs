using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>Egy vulkan: a talp kozeppontja (y = 0), a talp es a kraterperem sugara, a magassag.</summary>
    internal sealed record VolcanoSite(Vector3D<float> Position, float BaseRadius, float Height, float CraterRadius);

    /// <summary>Kor alaku lavafelszin: Center.Y a felszin magassaga (talajon 0, krater tetejen a vulkan magassaga).</summary>
    internal sealed record LavaArea(Vector3D<float> Center, float Radius);

    /// <summary>
    /// A palya elrendezese: rogzitett vulkanok es lavafoltok, valamint a seed alapjan veletlenszeruen
    /// (de mindig ugyanugy) elhelyezett aranyermek es energiagombok. Tisztan szamolo kod (GL nelkul).
    /// </summary>
    internal sealed class WorldLayout
    {
        public const float WorldRadius = 190f;
        public const float MaxAltitude = 80f;

        public const float ItemMaxDistance = 170f;   // a targyak legfeljebb ennyire vannak a palya kozepetol
        public const float ItemMinY = 4f;
        public const float ItemMaxY = 30f;
        public const float ItemSpacing = 6f;         // ket targy kozti minimalis tavolsag
        public const float VolcanoClearance = 5f;    // ennyivel a vulkan talpan kivul kezdodhet targy
        public const int MaxPlacementAttempts = 10000;

        // a negy vulkan es a hat lavafolt helye rogzitett (a palya "terkepe"); csak a targyak veletlenek
        private static readonly VolcanoSite[] FixedVolcanoes =
        {
            new(new Vector3D<float>(-90f, 0f, 60f), BaseRadius: 30f, Height: 35f, CraterRadius: 8f),
            new(new Vector3D<float>(110f, 0f, 80f), BaseRadius: 30f, Height: 35f, CraterRadius: 8f),
            new(new Vector3D<float>(60f, 0f, -120f), BaseRadius: 30f, Height: 35f, CraterRadius: 8f),
            new(new Vector3D<float>(-120f, 0f, -90f), BaseRadius: 30f, Height: 35f, CraterRadius: 8f),
        };

        private static readonly LavaArea[] FixedLavaPools =
        {
            new(new Vector3D<float>(40f, 0f, 30f), 10f),
            new(new Vector3D<float>(-50f, 0f, -20f), 14f),
            new(new Vector3D<float>(20f, 0f, -70f), 8f),
            new(new Vector3D<float>(-30f, 0f, 110f), 12f),
            new(new Vector3D<float>(130f, 0f, -20f), 11f),
            new(new Vector3D<float>(-140f, 0f, 30f), 9f),
        };

        private WorldLayout(
            IReadOnlyList<VolcanoSite> volcanoes,
            IReadOnlyList<LavaArea> lavaPools,
            IReadOnlyList<Vector3D<float>> goldPositions,
            IReadOnlyList<Vector3D<float>> energyPositions)
        {
            Volcanoes = volcanoes;
            LavaPools = lavaPools;
            GoldPositions = goldPositions;
            EnergyPositions = energyPositions;

            // a kraterek is lavafelszinek, a vulkan tetejenek magassagaban
            LavaAreas = lavaPools
                .Concat(volcanoes.Select(v => new LavaArea(v.Position + new Vector3D<float>(0f, v.Height, 0f), v.CraterRadius)))
                .ToList();
        }

        public IReadOnlyList<VolcanoSite> Volcanoes { get; }

        /// <summary>A talajszintu lavafoltok.</summary>
        public IReadOnlyList<LavaArea> LavaPools { get; }

        /// <summary>Minden lavafelszin: a talajszintu foltok es a kraterek.</summary>
        public IReadOnlyList<LavaArea> LavaAreas { get; }

        public IReadOnlyList<Vector3D<float>> GoldPositions { get; }

        public IReadOnlyList<Vector3D<float>> EnergyPositions { get; }

        public static WorldLayout Create(int seed, int goldCount = 25, int energyCount = 8)
        {
            // azonos seed -> azonos veletlenszam-sorozat -> mindig ugyanaz a palya
            var random = new Random(seed);
            var placed = new List<Vector3D<float>>();
            int attempts = 0;

            List<Vector3D<float>> gold = PlaceItems(goldCount, random, placed, ref attempts);
            List<Vector3D<float>> energy = PlaceItems(energyCount, random, placed, ref attempts);

            return new WorldLayout(FixedVolcanoes, FixedLavaPools, gold, energy);
        }

        /// <summary>A talaj (vagy vulkan) magassaga az adott vizszintes pontban.</summary>
        public float GroundHeightAt(float x, float z)
        {
            float height = 0f;

            foreach (VolcanoSite volcano in Volcanoes)
            {
                float d = HorizontalDistance(x, z, volcano.Position);

                float volcanoHeight;
                if (d <= volcano.CraterRadius)
                    volcanoHeight = volcano.Height;
                else if (d < volcano.BaseRadius)
                    // a kup oldala egyenletesen lejt a kraterperemtol (Height) a talpig (0)
                    volcanoHeight = volcano.Height * (volcano.BaseRadius - d) / (volcano.BaseRadius - volcano.CraterRadius);
                else
                    continue;

                height = MathF.Max(height, volcanoHeight);
            }

            return height;
        }

        /// <summary>
        /// Eluasito mintavetel: veletlen jelolteket general, es megtartja azokat, amelyek minden
        /// feltetelnek megfelelnek. A probalkozasok szama osszesitve korlatos, igy egy teljesithetetlen
        /// keres kivetelt dob vegtelen ciklus helyett.
        /// </summary>
        private static List<Vector3D<float>> PlaceItems(int count, Random random, List<Vector3D<float>> placed, ref int attempts)
        {
            var result = new List<Vector3D<float>>(count);

            while (result.Count < count)
            {
                if (++attempts > MaxPlacementAttempts)
                    throw new InvalidOperationException(
                        $"Could not place {count} items in {MaxPlacementAttempts} attempts (placed {placed.Count} in total)");

                // egyenletes eloszlas a korlapon: a sugar a gyokvonallal, kulonben a kozepen surusodnenek
                float angle = (float)(random.NextDouble() * 2.0 * Math.PI);
                float distance = ItemMaxDistance * MathF.Sqrt((float)random.NextDouble());
                float y = ItemMinY + (float)random.NextDouble() * (ItemMaxY - ItemMinY);
                var candidate = new Vector3D<float>(distance * MathF.Sin(angle), y, distance * MathF.Cos(angle));

                if (IsFree(candidate, placed))
                {
                    result.Add(candidate);
                    placed.Add(candidate);
                }
            }

            return result;
        }

        private static bool IsFree(Vector3D<float> candidate, List<Vector3D<float>> placed)
        {
            if (HorizontalDistance(candidate.X, candidate.Z, Vector3D<float>.Zero) > ItemMaxDistance)
                return false;

            foreach (VolcanoSite volcano in FixedVolcanoes)
            {
                if (HorizontalDistance(candidate.X, candidate.Z, volcano.Position) < volcano.BaseRadius + VolcanoClearance)
                    return false;
            }

            foreach (Vector3D<float> other in placed)
            {
                if ((candidate - other).Length < ItemSpacing)
                    return false;
            }

            return true;
        }

        private static float HorizontalDistance(float x, float z, Vector3D<float> point)
        {
            float dx = x - point.X;
            float dz = z - point.Z;
            return MathF.Sqrt(dx * dx + dz * dz);
        }
    }
}
