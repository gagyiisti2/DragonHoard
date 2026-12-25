using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// A palya hatarai: vizszintesen a WorldRadius sugaru kor, felul a MaxAltitude plafon, alul a talaj
    /// (vagy a vulkan oldala) + FlightController.MinAltitude. Igy a sarkany felcsuszik a vulkanon.
    /// </summary>
    internal static class WorldBounds
    {
        public static Vector3D<float> Clamp(Vector3D<float> position, WorldLayout layout)
        {
            float x = position.X;
            float z = position.Z;

            // a korbol kilepo pontot ugyanabban az iranyban visszahuzzuk a hatarra
            float horizontal = MathF.Sqrt(x * x + z * z);
            if (horizontal > WorldLayout.WorldRadius)
            {
                float scale = WorldLayout.WorldRadius / horizontal;
                x *= scale;
                z *= scale;
            }

            // elobb a plafon, utana a talaj: utkozeskor a talaj nyer (a sarkany ne keruljon a vulkan ala)
            float floor = layout.GroundHeightAt(x, z) + FlightController.MinAltitude;
            float y = MathF.Max(MathF.Min(position.Y, WorldLayout.MaxAltitude), floor);

            return new Vector3D<float>(x, y, z);
        }
    }
}
