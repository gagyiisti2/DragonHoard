using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    internal static class CameraMath
    {
        /// <summary>
        /// Kepparany (szelesseg / magassag) a framebuffer meretebol.
        /// Minimalizalt ablaknal a meret 0 lehet: ilyenkor 1, hogy a vetitesi matrix ne legyen vegtelen.
        /// </summary>
        public static float AspectRatio(Vector2D<int> framebufferSize)
        {
            if (framebufferSize.X <= 0 || framebufferSize.Y <= 0)
                return 1f;

            return (float)framebufferSize.X / framebufferSize.Y;
        }
    }
}
