using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Tests.Gameplay
{
    public class WorldLayoutTests
    {
        private const float Epsilon = 1e-4f;

        private static float HorizontalDistance(Vector3D<float> a, Vector3D<float> b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        private static List<Vector3D<float>> AllItems(WorldLayout layout) =>
            layout.GoldPositions.Concat(layout.EnergyPositions).ToList();

        [Fact]
        public void Create_IsDeterministicForSameSeed()
        {
            WorldLayout a = WorldLayout.Create(2026);
            WorldLayout b = WorldLayout.Create(2026);

            Assert.Equal(a.GoldPositions, b.GoldPositions);
            Assert.Equal(a.EnergyPositions, b.EnergyPositions);
        }

        [Fact]
        public void Create_DifferentSeedsDiffer()
        {
            Assert.NotEqual(WorldLayout.Create(1).GoldPositions, WorldLayout.Create(2).GoldPositions);
        }

        [Fact]
        public void Create_HasRequestedCounts()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            Assert.Equal(25, layout.GoldPositions.Count);
            Assert.Equal(8, layout.EnergyPositions.Count);
            Assert.Equal(4, layout.Volcanoes.Count);
            Assert.Equal(6, layout.LavaPools.Count);
            Assert.Equal(10, layout.LavaAreas.Count); // 6 folt + 4 krater
        }

        [Fact]
        public void Items_AreInsideWorldAndInHeightRange()
        {
            foreach (Vector3D<float> item in AllItems(WorldLayout.Create(2026)))
            {
                Assert.True(HorizontalDistance(item, Vector3D<float>.Zero) <= WorldLayout.ItemMaxDistance, $"item {item}");
                Assert.InRange(item.Y, WorldLayout.ItemMinY, WorldLayout.ItemMaxY);
            }
        }

        [Fact]
        public void Items_AvoidVolcanoesAndKeepSpacing()
        {
            WorldLayout layout = WorldLayout.Create(2026);
            List<Vector3D<float>> items = AllItems(layout);

            foreach (Vector3D<float> item in items)
            {
                foreach (VolcanoSite volcano in layout.Volcanoes)
                {
                    Assert.True(HorizontalDistance(item, volcano.Position) >= volcano.BaseRadius + WorldLayout.VolcanoClearance,
                        $"item {item} is too close to the volcano at {volcano.Position}");
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                for (int j = i + 1; j < items.Count; j++)
                    Assert.True((items[i] - items[j]).Length >= WorldLayout.ItemSpacing, $"items {i} and {j} overlap");
            }
        }

        [Fact]
        public void GroundHeightAt_FollowsVolcanoCone()
        {
            WorldLayout layout = WorldLayout.Create(2026);

            // tavol minden vulkantol: sik talaj
            Assert.Equal(0f, layout.GroundHeightAt(0f, 0f));

            // a (-90, 0, 60) vulkan kozepe (kraterperemen belul): a teljes magassag
            Assert.True(MathF.Abs(layout.GroundHeightAt(-90f, 60f) - 35f) < Epsilon);

            // d = 19: felut a kraterperem (8) es a talp (30) kozott -> a magassag fele
            Assert.True(MathF.Abs(layout.GroundHeightAt(-90f + 19f, 60f) - 17.5f) < Epsilon);
        }

        [Fact]
        public void Create_ImpossibleRequest_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => WorldLayout.Create(2026, goldCount: 5000));
        }
    }
}
