using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>Utkozesvizsgalat gombokkel: a sarkanyt es a targyakat egy-egy gombbel kozelitjuk.</summary>
    internal static class Collision
    {
        /// <summary>Atfedes, ha a kozeppontok tavolsaga legfeljebb a sugarak osszege (az erintes is szamit).</summary>
        public static bool SpheresOverlap(Vector3D<float> a, float radiusA, Vector3D<float> b, float radiusB)
        {
            // negyzetes tavolsaggal hasonlitunk: nem kell gyokot vonni
            float radiusSum = radiusA + radiusB;
            Vector3D<float> d = a - b;
            return d.X * d.X + d.Y * d.Y + d.Z * d.Z <= radiusSum * radiusSum;
        }
    }
}
