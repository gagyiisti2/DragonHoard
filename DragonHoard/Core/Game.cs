using ImGuiNET;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;

namespace DragonHoard.Core
{
    /// <summary>
    /// A jatek "gerince": feliratkozik az ablak esemenyeire, es osszefogja a tobbi reszt.
    ///   Load    - egyszer, induláskor: GL, input, eroforrasok
    ///   Update  - minden kepkockaban: jatekallapot frissitese (GL-hivas NEM lehet itt)
    ///   Render  - minden kepkockaban: rajzolas
    ///   Closing - bezaraskor: a GPU-s eroforrasok felszabaditasa, amig a GL kontextus meg el
    /// </summary>
    internal sealed class Game : IDisposable
    {
        private readonly IWindow window;

        private GL gl = null!;
        private IInputContext input = null!;
        private ImGuiController imGui = null!;

        public Game(IWindow window)
        {
            this.window = window;

            window.Load += OnLoad;
            window.Update += OnUpdate;
            window.Render += OnRender;
            window.FramebufferResize += OnFramebufferResize;
            window.Closing += OnClosing;
        }

        private void OnLoad()
        {
            gl = window.CreateOpenGL();
            input = window.CreateInput();
            imGui = new ImGuiController(gl, window, input);

            // sotet, vorosesbarna hatter - amig nincs skybox
            gl.ClearColor(0.15f, 0.05f, 0.03f, 1f);

            gl.Enable(EnableCap.DepthTest);
            gl.DepthFunc(DepthFunction.Lequal); // Lequal: a skybox (melyseg = 1) is atmegy majd

            gl.Enable(EnableCap.CullFace);
            gl.CullFace(TriangleFace.Back);
        }

        private void OnUpdate(double deltaTime)
        {
            imGui.Update((float)deltaTime);
        }

        private void OnRender(double deltaTime)
        {
            gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            DrawDebugWindow();

            imGui.Render();
        }

        private static void DrawDebugWindow()
        {
            ImGui.Begin("Debug", ImGuiWindowFlags.AlwaysAutoResize);
            // az ImGui sajat, kisimitott FPS-erteke (nem ugral kepkockankent)
            ImGui.Text($"FPS: {ImGui.GetIO().Framerate:F0}");
            ImGui.End();
        }

        private void OnFramebufferResize(Vector2D<int> size)
        {
            gl.Viewport(size);
        }

        private void OnClosing()
        {
            // a GL kontextus itt meg el, ezert itt kell felszabaditani mindent, ami a GPU-n van
            imGui.Dispose();
            input.Dispose();
        }

        public void Dispose()
        {
            // a window.Run() utan fut, amikor a GL kontextus mar nem el: itt csak leiratkozunk
            window.Load -= OnLoad;
            window.Update -= OnUpdate;
            window.Render -= OnRender;
            window.FramebufferResize -= OnFramebufferResize;
            window.Closing -= OnClosing;
        }
    }
}
