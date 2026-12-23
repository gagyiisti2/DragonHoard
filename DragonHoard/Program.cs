using DragonHoard.Core;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace DragonHoard
{
    internal class Program
    {
        static void Main(string[] args)
        {
            WindowOptions options = WindowOptions.Default;
            options.Title = "DragonHoard";
            options.Size = new Vector2D<int>(1280, 720);

            options.PreferredDepthBufferBits = 24;

            // a kepfrissitest a monitorhoz igazitja (nincs szakadozas, nem porog feleslegesen a GPU)
            options.VSync = true;

            using IWindow window = Window.Create(options);
            using var game = new Game(window);

            window.Run();
        }
    }
}
