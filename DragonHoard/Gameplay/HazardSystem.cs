using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>A lava sebzese: ha a sarkany alacsonyan repul egy lavafelszin felett, fogy az eletereje.</summary>
    internal static class HazardSystem
    {
        public const float LavaDamageHeight = 4f;      // ennyire a felszin felett meg sebez
        public const float LavaDamagePerSecond = 25f;

        /// <summary>
        /// Kepkockankent legfeljebb egyszer sebez (atfedo foltok felett sem duplan).
        /// Visszaadja, hogy a sarkany lava felett van-e (a HUD figyelmeztetesehez).
        /// </summary>
        public static bool ApplyLava(Vector3D<float> dragonPosition, IReadOnlyList<LavaArea> areas,
            float dt, GameState state)
        {
            foreach (LavaArea area in areas)
            {
                float dx = dragonPosition.X - area.Center.X;
                float dz = dragonPosition.Z - area.Center.Z;
                bool above = dx * dx + dz * dz <= area.Radius * area.Radius;

                float heightAboveSurface = dragonPosition.Y - area.Center.Y;
                bool low = heightAboveSurface >= 0f && heightAboveSurface < LavaDamageHeight;

                if (above && low)
                {
                    // az elso talalatnal megallunk: atfedo foltok felett sem sebez duplan
                    state.TakeDamage(LavaDamagePerSecond * dt);
                    return true;
                }
            }

            return false;
        }
    }
}
