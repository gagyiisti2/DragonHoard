using DragonHoard.Assets;
using DragonHoard.Gameplay;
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

        // a jatekos sarkanya: a helye/iranya es a repulesmodell (tisztan szamolo resz, GL nelkul)
        private readonly Transform dragonTransform = new() { Position = new Vector3D<float>(0f, 10f, 0f) };
        private readonly FlightController flight = new();

        // ket valtogathato kamera (C billentyu); mindketto minden kepkockaban koveti a sarkanyt
        private readonly ThirdPersonCamera thirdPersonCamera = new();
        private readonly FirstPersonCamera firstPersonCamera = new();
        private CameraMode cameraMode = CameraMode.ThirdPerson;

        public Game(IWindow window)
        {
            this.window = window;

            window.Load += OnLoad;
            window.Update += OnUpdate;
            window.Render += OnRender;
            window.FramebufferResize += OnFramebufferResize;
            window.Closing += OnClosing;
        }

        private ICamera ActiveCamera =>
            cameraMode == CameraMode.ThirdPerson ? thirdPersonCamera : (ICamera)firstPersonCamera;

        private void OnLoad()
        {
            gl = window.CreateOpenGL();
            input = window.CreateInput();
            keyboard = input.Keyboards.FirstOrDefault()
                ?? throw new InvalidOperationException("No keyboard found.");
            keyboard.KeyDown += OnKeyDown;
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

            // a kamerak azonnal a helyukre kerulnek (kulonben az elso masodpercben az origobol "repulnenek be")
            thirdPersonCamera.Snap(dragonTransform);
            firstPersonCamera.Follow(dragonTransform);
        }

        private void OnUpdate(double deltaTime)
        {
            float dt = (float)deltaTime;

            flight.Update(dragonTransform, ReadFlightInput(), dt);

            thirdPersonCamera.Follow(dragonTransform, dt);
            firstPersonCamera.Follow(dragonTransform);

            imGui.Update(dt);
        }

        /// <summary>
        /// Folyamatos iranyitas: amig a billentyu le van nyomva, addig hat (a dt-t a FlightController kezeli).
        /// </summary>
        private FlightInput ReadFlightInput()
        {
            // ha egy ImGui-mezobe irunk, ne iranyitsuk kozben a sarkanyt
            if (ImGui.GetIO().WantCaptureKeyboard)
                return default;

            return new FlightInput(
                Turn: Axis(Key.D, Key.A),
                Climb: Axis(Key.W, Key.S),
                Throttle: Axis(Key.ShiftLeft, Key.ControlLeft));
        }

        /// <summary>+1, ha csak a pozitiv billentyu van lenyomva, -1, ha csak a negativ, kulonben 0.</summary>
        private float Axis(Key positive, Key negative)
        {
            float value = 0f;
            if (keyboard.IsKeyPressed(positive)) value += 1f;
            if (keyboard.IsKeyPressed(negative)) value -= 1f;
            return value;
        }

        /// <summary>
        /// Egyszeri lenyomasra reagalo billentyuk (esemenybol, nem lekerdezessel: igy egy lenyomas
        /// pontosan egy valtas, akarmeddig tartjuk lenyomva).
        /// </summary>
        private void OnKeyDown(IKeyboard sender, Key key, int scancode)
        {
            if (ImGui.GetIO().WantCaptureKeyboard)
                return;

            if (key == Key.C)
                cameraMode = cameraMode.Next();
        }

        private void OnRender(double deltaTime)
        {
            gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            ICamera camera = ActiveCamera;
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
            DrawLit(dragon, dragonTransform.ModelMatrix, new Vector4D<float>(1f, 1f, 1f, 1f),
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
            ImGui.Text($"Camera: {cameraMode}");

            Vector3D<float> position = dragonTransform.Position;
            ImGui.Text($"Dragon: ({position.X:F1}, {position.Y:F1}, {position.Z:F1})  speed: {flight.Speed:F1}");
            ImGui.Text("A/D turn, W/S climb, Shift/Ctrl speed, C camera");
            ImGui.End();
        }

        private void OnFramebufferResize(Vector2D<int> size)
        {
            gl.Viewport(size);
        }

        private void OnClosing()
        {
            // az input itt szunik meg, ezert itt iratkozunk le a billentyuzet esemenyerol
            keyboard.KeyDown -= OnKeyDown;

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
