using DragonHoard.Assets;
using DragonHoard.Rendering;
using DragonHoard.Rendering.Cameras;
using ImGuiNET;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;
using Texture = DragonHoard.Rendering.Texture;

namespace DragonHoard.Core
{
    /// <summary>
    /// A jatek "gerince": feliratkozik az ablak esemenyeire, es osszefogja a tobbi reszt.
    ///   Load    - egyszer, indulaskor: GL, input, eroforrasok
    ///   Update  - minden kepkockaban: jatekallapot frissitese (GL-hivas NEM lehet itt)
    ///   Render  - minden kepkockaban: rajzolas
    ///   Closing - bezaraskor: a GPU-s eroforrasok felszabaditasa, amig a GL kontextus meg el
    /// </summary>
    internal sealed class Game : IDisposable
    {
        private const float FieldOfView = MathF.PI / 3f; // 60 fok
        private const float NearPlane = 0.1f;
        private const float FarPlane = 1000f;

        private const float CameraRotationSpeed = MathF.PI / 2f; // 90 fok masodpercenkent
        private const float DragonWingspan = 6f;

        private readonly IWindow window;

        private GL gl = null!;
        private IInputContext input = null!;
        private IKeyboard keyboard = null!;
        private ImGuiController imGui = null!;

        private ShaderProgram litShader = null!;
        private Mesh ground = null!;
        private Mesh dragon = null!;
        private Texture dragonTexture = null!;
        private Skybox skybox = null!;
        private readonly OrbitCamera camera = new OrbitCamera(new Vector3D<float>(0f, 3f, 0f), distance: 12f, yaw: 0f, pitch: 0.3f);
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
            keyboard = input.Keyboards.FirstOrDefault()
                ?? throw new InvalidOperationException("No keyboard found.");
            imGui = new ImGuiController(gl, window, input);

            gl.ClearColor(0.15f, 0.05f, 0.03f, 1f);

            gl.Enable(EnableCap.DepthTest);
            gl.DepthFunc(DepthFunction.Lequal); // Lequal: a skybox (melyseg = 1) is atmegy majd

            gl.Enable(EnableCap.CullFace);
            gl.CullFace(TriangleFace.Back);

            litShader = ShaderProgram.FromResources(gl, ResourceLoader.ForGame, "Shaders/lit.vert", "Shaders/lit.frag");
            ground = new Mesh(gl, Primitives.Plane(400f, 40f));

            MeshData dragonData = ColladaReader.Read(
                ResourceLoader.ForGame.ReadText("Resources/Models/dragon.dae"), texcoordSet: 1);
            dragon = new Mesh(gl, MeshTools.Normalize(dragonData, DragonWingspan));
            dragonTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/dragon.jpg");
            skybox = new Skybox(gl, ResourceLoader.ForGame, "Resources/Skybox/skybox.png");
        }


        private void OnUpdate(double deltaTime)
        {
            float dt = (float)deltaTime;

            UpdateCamera(dt);

            imGui.Update(dt);
        }

        /// <summary>
        /// Folyamatos iranyitas: amig a billentyu le van nyomva, a kamera forog.
        /// A deltaTime-mal valo szorzas miatt a sebesseg nem fugg a kepkockaszamtol.
        /// </summary>
        private void UpdateCamera(float dt)
        {
            // ha egy ImGui-mezobe irunk, ne mozogjon a kamera (a Rubik-kockanal tanultuk)
            if (ImGui.GetIO().WantCaptureKeyboard)
                return;

            float yawInput = 0f;
            float pitchInput = 0f;
            if (keyboard.IsKeyPressed(Key.Left)) yawInput -= 1f;
            if (keyboard.IsKeyPressed(Key.Right)) yawInput += 1f;
            if (keyboard.IsKeyPressed(Key.Up)) pitchInput += 1f;
            if (keyboard.IsKeyPressed(Key.Down)) pitchInput -= 1f;

            camera.Rotate(yawInput * CameraRotationSpeed * dt, pitchInput * CameraRotationSpeed * dt);

            // 1: masodpercenkent felere kozelit, 2: ketszeresre tavolodik
            if (keyboard.IsKeyPressed(Key.Number1)) camera.Zoom(MathF.Pow(0.5f, dt));
            if (keyboard.IsKeyPressed(Key.Number2)) camera.Zoom(MathF.Pow(2f, dt));
        }

        private void OnRender(double deltaTime)
        {
            gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            Matrix4X4<float> view = camera.ViewMatrix;
            Matrix4X4<float> projection = Matrix4X4.CreatePerspectiveFieldOfView(
                FieldOfView, CameraMath.AspectRatio(window.FramebufferSize), NearPlane, FarPlane);

            // a kepkockara kozos uniformok
            litShader.Use();
            litShader.SetUniform("uView", view);
            litShader.SetUniform("uProjection", projection);
            litShader.SetUniform("uLightPos", new Vector3D<float>(200f, 300f, 100f));
            litShader.SetUniform("uLightColor", new Vector3D<float>(1f, 1f, 1f));
            litShader.SetUniform("uViewPos", camera.Position);
            
            DrawLit(ground, Matrix4X4<float>.Identity, new Vector4D<float>(0.25f, 0.12f, 0.08f, 1f), shininess: 8f);

            // a szarnyhartya egyoldalu: hatlap-eldobassal az egyik oldalrol eltunne
            gl.Disable(EnableCap.CullFace);
            DrawLit(dragon, Matrix4X4.CreateTranslation(0f, 3f, 0f), new Vector4D<float>(1f, 1f, 1f, 1f),
                shininess: 16f, texture: dragonTexture);
            gl.Enable(EnableCap.CullFace);
            // az egbolt a jelenet UTAN: a melysege 1, ezert csak a szabad hatterben latszik
            skybox.Draw(CameraMath.WithoutTranslation(view), projection);

            DrawDebugWindow();

            imGui.Render();
        }

        /// <summary>
        /// Egy objektum kirajzolasa a lit shaderrel (a Use() es a kozos uniformok mar be vannak allitva).
        /// Texturanal a color szorzokent hat, ezert texturas objektumnal feher a szokasos.
        /// </summary>
        private void DrawLit(Mesh mesh, Matrix4X4<float> model, Vector4D<float> color, float shininess,
            Texture? texture = null)
        {
            litShader.SetUniform("uModel", model);
            litShader.SetUniform("uNormal", Transforms.NormalMatrix(model));
            litShader.SetUniform("uColor", color);
            litShader.SetUniform("uShininess", shininess);

            if (texture is not null)
            {
                texture.Bind(TextureUnit.Texture0);
                litShader.SetUniform("uTexture", 0);   // a sampler a 0-s texturaegysegbol olvas
                litShader.SetUniform("uHasTexture", 1);
            }
            else
            {
                litShader.SetUniform("uHasTexture", 0);
            }

            mesh.Draw();
        }

        private void DrawDebugWindow()
        {
            ImGui.Begin("Debug", ImGuiWindowFlags.AlwaysAutoResize);
            // az ImGui sajat, kisimitott FPS-erteke (nem ugral kepkockankent)
            ImGui.Text($"FPS: {ImGui.GetIO().Framerate:F0}");

            Vector3D<float> position = camera.Position;
            ImGui.Text($"Camera: ({position.X:F1}, {position.Y:F1}, {position.Z:F1})  distance: {camera.Distance:F1}");
            ImGui.Text("Arrows: rotate, 1/2: zoom in/out");
            ImGui.End();
        }

        private void OnFramebufferResize(Vector2D<int> size)
        {
            gl.Viewport(size);
        }

        private void OnClosing()
        {
            // a GL kontextus itt meg el, ezert itt kell felszabaditani mindent, ami a GPU-n van
            skybox.Dispose();
            dragon.Dispose();
            ground.Dispose();
            dragonTexture.Dispose();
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
