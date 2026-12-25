using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>A targyak felvetele: amihez a sarkany hozzaer, az eltunik, es noveli az aranyat vagy az energiat.</summary>
    internal static class PickupSystem
    {
        public const float DragonRadius = 2f;

        /// <summary>
        /// Felveszi a sarkany altal erintett, meg fel nem vett targyakat; visszaadja, hanyat vett fel.
        /// Ha a jatek mar nem fut, semmit sem csinal.
        /// </summary>
        public static int CollectTouching(Vector3D<float> dragonPosition, IReadOnlyList<Collectible> items,
            float time, GameState state)
        {
            if (state.Status != GameStatus.Playing)
                return 0;

            int collected = 0;
            foreach (Collectible item in items)
            {
                if (item.IsCollected || !Collision.SpheresOverlap(dragonPosition, DragonRadius, item.Position(time), item.Radius))
                    continue;

                item.IsCollected = true;
                if (item.Kind == CollectibleKind.Gold)
                    state.CollectGold();
                else
                    state.CollectEnergy();
                collected++;
            }

            return collected;
        }
    }
}
