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

        /// <summary>
        /// A nezetmatrix eltolas nelkul (csak a forgatas marad). A skyboxhoz kell:
        /// igy a kamera mozgasa nem viszi kozelebb az egboltot, csak a forgasa latszik - vegtelen tavolinak hat.
        /// Sorvektoros konvencioban az eltolas az utolso sorban (M41, M42, M43) van.
        /// </summary>
        public static Matrix4X4<float> WithoutTranslation(Matrix4X4<float> view)
        {
            view.M41 = 0f;
            view.M42 = 0f;
            view.M43 = 0f;
            return view;
        }
    }
}
