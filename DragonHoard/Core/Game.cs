using DragonHoard.Assets;
using DragonHoard.Rendering;
using DragonHoard.Rendering.Cameras;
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
        private const float FieldOfView = MathF.PI / 3f; // 60 fok
        private const float NearPlane = 0.1f;
        private const float FarPlane = 1000f;

        private readonly IWindow window;

        private GL gl = null!;
        private IInputContext input = null!;
        private ImGuiController imGui = null!;

        private ShaderProgram litShader = null!;
        private Mesh cube = null!;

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

            litShader = ShaderProgram.FromResources(gl, ResourceLoader.ForGame, "Shaders/lit.vert", "Shaders/lit.frag");
            cube = new Mesh(gl, Primitives.Cube());
        }

        private void OnUpdate(double deltaTime)
        {
            imGui.Update((float)deltaTime);
        }

        private void OnRender(double deltaTime)
        {
            gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // egyelore rogzitett kamera: elolrol, kicsit felulrol nez az origora
            var cameraPosition = new Vector3D<float>(0f, 2f, 5f);
            Matrix4X4<float> view = Matrix4X4.CreateLookAt(cameraPosition, Vector3D<float>.Zero, Vector3D<float>.UnitY);
            Matrix4X4<float> projection = Matrix4X4.CreatePerspectiveFieldOfView(
                FieldOfView, CameraMath.AspectRatio(window.FramebufferSize), NearPlane, FarPlane);

            // a kepkockara kozos uniformok
            litShader.Use();
            litShader.SetUniform("uView", view);
            litShader.SetUniform("uProjection", projection);
            litShader.SetUniform("uLightPos", new Vector3D<float>(5f, 10f, 5f));
            litShader.SetUniform("uLightColor", new Vector3D<float>(1f, 1f, 1f));
            litShader.SetUniform("uViewPos", cameraPosition);

            DrawLit(cube, Matrix4X4<float>.Identity, new Vector4D<float>(0.8f, 0.3f, 0.1f, 1f), shininess: 32f);

            DrawDebugWindow();

            imGui.Render();
        }

        /// <summary>
        /// Egy objektum kirajzolasa a lit shaderrel (a Use() es a kozos uniformok mar be vannak allitva).
        /// </summary>
        private void DrawLit(Mesh mesh, Matrix4X4<float> model, Vector4D<float> color, float shininess)
        {
            litShader.SetUniform("uModel", model);
            litShader.SetUniform("uNormal", Transforms.NormalMatrix(model));
            litShader.SetUniform("uColor", color);
            litShader.SetUniform("uHasTexture", 0);
            litShader.SetUniform("uShininess", shininess);

            mesh.Draw();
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
            cube.Dispose();
            litShader.Dispose();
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
