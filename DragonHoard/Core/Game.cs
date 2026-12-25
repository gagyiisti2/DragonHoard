using DragonHoard.Assets;
using DragonHoard.Gameplay;
using DragonHoard.Rendering;
using DragonHoard.Rendering.Cameras;
using DragonHoard.UI;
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
        private const int WorldSeed = 2026;

        // a ko textura kekesszurke; ezzel a szorzoval melegebb, vulkanikusabb arnyalatot kap
        private static readonly Vector4D<float> RockTint = new(1f, 0.82f, 0.7f, 1f);
        private static readonly Vector4D<float> GoldColor = new(1f, 0.78f, 0.2f, 1f);
        private static readonly Vector4D<float> LavaColor = new(1f, 0.55f, 0.2f, 1f);
        private static readonly Vector4D<float> EnergyColor = new(0.35f, 0.85f, 1f, 1f);
        private static readonly Vector2D<float> LavaFlow = new(0.02f, 0.01f);
        private static readonly Vector3D<float> DragonStart = new(0f, 10f, 0f);
        private static readonly Vector4D<float> White = new(1f, 1f, 1f, 1f);
        private static readonly Vector4D<float> StunnedTint = new(0.5f, 0.55f, 0.9f, 1f);
        private const int EnemyCount = 4;
        private const float MinGuardAltitude = 15f;

        // a tuz sprite-jai: a tuzlabda animalt (5x5 kepkocka, 24 kepkocka/s), a bomba fenyudvara egyetlen kep
        private const int FireSheetGrid = 5;
        private const int FireSheetFrames = 25;
        private const float FireSheetFps = 24f;
        private const float FireballSpriteSize = 3f;
        private const float BombGlowSize = 8f;
        private static readonly Vector4D<float> BombGlowColor = new(1f, 0.6f, 0.3f, 0.7f);
        private static readonly Vector4D<float> EnemyFireTint = new(0.7f, 0.4f, 1f, 1f);   // lila lang: az ellenseg tuze

        private readonly IWindow window;

        private GL gl = null!;
        private IInputContext input = null!;
        private IKeyboard keyboard = null!;
        private ImGuiController imGui = null!;

        private ShaderProgram litShader = null!;
        private ShaderProgram glowShader = null!;
        private Mesh ground = null!;
        private Mesh dragon = null!;
        private Mesh volcanoMesh = null!;
        private Mesh lavaDiskMesh = null!;
        private Mesh coinMesh = null!;
        private Mesh orbMesh = null!;
        private Mesh enemyMesh = null!;
        private Mesh bombMesh = null!;
        private Texture dragonTexture = null!;
        private Texture groundTexture = null!;
        private Texture rockTexture = null!;
        private Texture lavaTexture = null!;
        private Texture enemyTexture = null!;
        private Texture fireSheetTexture = null!;
        private Texture fireGlowTexture = null!;
        private SpriteRenderer spriteRenderer = null!;
        private Skybox skybox = null!;

        // a palya: rogzitett vulkanok es lavafoltok, seed alapjan elhelyezett ermek es gombok
        private readonly WorldLayout layout = WorldLayout.Create(WorldSeed);
        private readonly List<Collectible> collectibles = new();

        // ellenseges sarkanyok (az elso negy erme korul koroznek), a vulkanok kilovoi es a repulo lovedekek
        private readonly List<EnemyDragon> enemies = new();
        private readonly VolcanoLauncher launcher;
        private readonly List<Projectile> projectiles = new();

        // a jatek kezdete ota eltelt ido (a lebegeshez, forgashoz es a lava folyasahoz)
        private float time;

        // a jatekos sarkanya: a helye/iranya es a repulesmodell (tisztan szamolo resz, GL nelkul)
        private readonly Transform dragonTransform = new() { Position = DragonStart };
        private FlightController flight = new();

        // a jatek allapota (arany, elet, energia, ido) es hogy a sarkany eppen lava felett van-e
        private readonly GameState state = new();
        private bool inLava;
        private bool showDebug;

        // ket valtogathato kamera (C billentyu); mindketto minden kepkockaban koveti a sarkanyt
        private readonly ThirdPersonCamera thirdPersonCamera = new();
        private readonly FirstPersonCamera firstPersonCamera = new();
        private CameraMode cameraMode = CameraMode.ThirdPerson;

        public Game(IWindow window)
        {
            this.window = window;

            collectibles.AddRange(layout.GoldPositions.Select(p => new Collectible(CollectibleKind.Gold, p)));
            collectibles.AddRange(layout.EnergyPositions.Select(p => new Collectible(CollectibleKind.Energy, p)));

            // mindegyik orzo mas szogbol indul a korpalyajan, igy nem egyszerre fordulnak
            for (int i = 0; i < EnemyCount; i++)
            {
                // legalabb MinGuardAltitude magasan korozik: egy alacsony erme melletti vulkan oldala
                // kulonben a korpalya ala nyulna, es a visszatero sarkany sosem erne vissza a korere
                Vector3D<float> gold = layout.GoldPositions[i];
                var home = new Vector3D<float>(gold.X, MathF.Max(gold.Y, MinGuardAltitude), gold.Z);
                enemies.Add(new EnemyDragon(home, startAngle: i * MathF.PI / 2f));
            }
            launcher = new VolcanoLauncher(layout, WorldSeed);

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
            glowShader = ShaderProgram.FromResources(gl, ResourceLoader.ForGame, "Shaders/lit.vert", "Shaders/glow.frag");

            // a talaj szele 1000 egysegre van, a tavolsik mogott: nem latszik, hol er veget
            ground = new Mesh(gl, Primitives.Plane(2000f, 200f));
            volcanoMesh = new Mesh(gl, Primitives.Frustum(30f, 8f, 35f, 32, 4f));
            lavaDiskMesh = new Mesh(gl, Primitives.Disk(1f, 32, 1f));       // egysegsugaru, rajzolaskor meretezve
            coinMesh = new Mesh(gl, Primitives.Cylinder(1f, 0.15f, 24));
            orbMesh = new Mesh(gl, Primitives.Sphere(1.2f, 24, 16));
            bombMesh = new Mesh(gl, Primitives.Sphere(2.5f, 16, 12));   // a talalati sugarral egyezik

            groundTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/ground.jpg");
            rockTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/rock.jpg");
            lavaTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/lava.jpg");

            // ugyanaz a modell ket uv-keszlettel: a jatekosnak az 1-es (sotet textura), az ellensegnek a 0-s (szurke)
            string dragonXml = ResourceLoader.ForGame.ReadText("Resources/Models/dragon.dae");
            dragon = new Mesh(gl, MeshTools.Normalize(ColladaReader.Read(dragonXml, texcoordSet: 1), DragonWingspan));
            enemyMesh = new Mesh(gl, MeshTools.Normalize(ColladaReader.Read(dragonXml, texcoordSet: 0), DragonWingspan));
            dragonTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/dragon.jpg");
            enemyTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/enemy.jpg");

            // a sprite-ok szelen ne szivarogjon at a szomszedos kepkocka / a tuloldal: ClampToEdge
            spriteRenderer = new SpriteRenderer(gl, ResourceLoader.ForGame);
            fireSheetTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/fire_sheet.png",
                new TextureOptions(Repeat: false));
            fireGlowTexture = Texture.FromResource(gl, ResourceLoader.ForGame, "Resources/Textures/fire.png",
                new TextureOptions(Repeat: false));
            skybox = new Skybox(gl, ResourceLoader.ForGame, "Resources/Skybox/skybox.png");

            // a kamerak azonnal a helyukre kerulnek (kulonben az elso masodpercben az origobol "repulnenek be")
            thirdPersonCamera.Snap(dragonTransform);
            firstPersonCamera.Follow(dragonTransform);
        }

        private void OnUpdate(double deltaTime)
        {
            float dt = (float)deltaTime;
            time += dt;

            // a jatek vege utan a sarkany megall (a kamera es az animaciok mennek tovabb)
            if (state.Status == GameStatus.Playing)
                flight.Update(dragonTransform, ReadFlightInput(), dt);

            // palyahatar, plafon, talaj es vulkan: a sarkany felcsuszik a vulkan oldalan
            dragonTransform.Position = WorldBounds.Clamp(dragonTransform.Position, layout);

            PickupSystem.CollectTouching(dragonTransform.Position, collectibles, time, state);
            inLava = state.Status == GameStatus.Playing
                && HazardSystem.ApplyLava(dragonTransform.Position, layout.LavaAreas, dt, state);
            state.Update(dt);

            UpdateEnemiesAndProjectiles(dt);

            thirdPersonCamera.Follow(dragonTransform, dt);
            firstPersonCamera.Follow(dragonTransform);

            imGui.Update(dt);
        }

        /// <summary>
        /// Az onalloan mozgo ellenfelek es lovedekek, majd a talalatok. A jatek vege utan is mozognak
        /// (a vilag el), de a CombatSystem ilyenkor mar nem sebez.
        /// </summary>
        private void UpdateEnemiesAndProjectiles(float dt)
        {
            foreach (EnemyDragon enemy in enemies)
            {
                enemy.Update(dt, dragonTransform.Position);
                // az ellenseg se repuljon vulkanba vagy a palyan kivulre
                enemy.Transform.Position = WorldBounds.Clamp(enemy.Transform.Position, layout);

                // uldozes kozben tuzet okad a jatekosra (a jatek vege utan mar nem)
                if (state.Status == GameStatus.Playing && enemy.TryShoot(dragonTransform.Position) is Projectile shot)
                    projectiles.Add(shot);
            }

            projectiles.AddRange(launcher.Update(dt, dragonTransform.Position));
            foreach (Projectile projectile in projectiles)
                projectile.Update(dt, layout);

            CombatSystem.Resolve(dragonTransform.Position, enemies, projectiles, state);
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

            switch (key)
            {
                case Key.C:
                    cameraMode = cameraMode.Next();
                    break;

                case Key.F1:
                    showDebug = !showDebug;
                    break;

                // egy lenyomas = egy tuzlabda (ha van energia)
                case Key.Space when state.Status == GameStatus.Playing:
                    CombatSystem.TryBreatheFire(dragonTransform, state, projectiles);
                    break;

                // uj jatek csak a jatek vegen (jatek kozben egy veletlen R ne torolje az eredmenyt)
                case Key.R when state.Status != GameStatus.Playing:
                    RestartGame();
                    break;
            }
        }

        /// <summary>Minden a kezdoallapotba: jatekallapot, targyak, a sarkany helye es sebessege, kamera.</summary>
        private void RestartGame()
        {
            state.Reset();
            foreach (Collectible item in collectibles)
                item.IsCollected = false;

            dragonTransform.Position = DragonStart;
            dragonTransform.Yaw = 0f;
            dragonTransform.Pitch = 0f;
            dragonTransform.Roll = 0f;
            flight = new FlightController();

            foreach (EnemyDragon enemy in enemies)
                enemy.Reset();
            launcher.Reset();
            projectiles.Clear();

            thirdPersonCamera.Snap(dragonTransform);
            firstPersonCamera.Follow(dragonTransform);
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

            DrawWorld();

            // a szarnyhartya egyoldalu: hatlap-eldobassal az egyik oldalrol eltunne
            gl.Disable(EnableCap.CullFace);
            DrawLit(dragon, dragonTransform.ModelMatrix, new Vector4D<float>(1f, 1f, 1f, 1f),
                shininess: 16f, texture: dragonTexture);

            // kiutve kekes es porog (a Roll-t az EnemyDragon allitja)
            foreach (EnemyDragon enemy in enemies)
            {
                Vector4D<float> tint = enemy.State == EnemyState.Stunned ? StunnedTint : White;
                DrawLit(enemyMesh, enemy.Transform.ModelMatrix, tint, shininess: 16f, texture: enemyTexture);
            }
            gl.Enable(EnableCap.CullFace);

            DrawGlowingObjects(view, projection);

            // az egbolt a jelenet UTAN: a melysege 1, ezert csak a szabad hatterben latszik
            skybox.Draw(CameraMath.WithoutTranslation(view), projection);

            // a sprite-ok a skybox UTAN: nem irnak a melysegpufferbe, igy a skybox felulirna oket
            DrawSprites(view, projection);

            if (showDebug)
                DrawDebugWindow();
            Hud.Draw(state, inLava);

            imGui.Render();
        }

        /// <summary>A megvilagitott vilag: talaj, vulkanok, aranyermek (a lit shader mar be van allitva).</summary>
        private void DrawWorld()
        {
            DrawLit(ground, Matrix4X4<float>.Identity, RockTint, shininess: 4f, texture: groundTexture);

            foreach (VolcanoSite volcano in layout.Volcanoes)
                DrawLit(volcanoMesh, Matrix4X4.CreateTranslation(volcano.Position), RockTint, shininess: 4f, texture: rockTexture);

            foreach (Collectible coin in collectibles)
            {
                if (coin.IsCollected || coin.Kind != CollectibleKind.Gold)
                    continue;

                // a henger tengelye Y: elobb felallitjuk (X korul 90 fok), aztan a fuggoleges tengely korul forog
                Matrix4X4<float> model = Matrix4X4.CreateRotationX(MathF.PI / 2f)
                    * Matrix4X4.CreateRotationY(coin.SpinAngle(time))
                    * Matrix4X4.CreateTranslation(coin.Position(time));
                DrawLit(coinMesh, model, GoldColor, shininess: 64f);
            }
        }

        /// <summary>Az onvilagito objektumok a glow shaderrel: lavafoltok, kraterek, energiagombok.</summary>
        private void DrawGlowingObjects(Matrix4X4<float> view, Matrix4X4<float> projection)
        {
            glowShader.Use();
            glowShader.SetUniform("uView", view);
            glowShader.SetUniform("uProjection", projection);
            glowShader.SetUniform("uTime", time);

            // a lava a talaj (vagy a krater) sikjaban van: a polygon offset kozelebb tolja a melysegben,
            // hogy tavolrol se villodzzon a talajjal (z-fighting)
            gl.Enable(EnableCap.PolygonOffsetFill);
            gl.PolygonOffset(-2f, -2f);

            foreach (LavaArea pool in layout.LavaPools)
            {
                Matrix4X4<float> model = Matrix4X4.CreateScale(pool.Radius)
                    * Matrix4X4.CreateTranslation(pool.Center + new Vector3D<float>(0f, 0.05f, 0f));
                DrawGlow(lavaDiskMesh, model, LavaColor, pulse: 0.15f, lavaTexture, LavaFlow);
            }

            foreach (VolcanoSite volcano in layout.Volcanoes)
            {
                Matrix4X4<float> model = Matrix4X4.CreateScale(volcano.CraterRadius)
                    * Matrix4X4.CreateTranslation(volcano.Position + new Vector3D<float>(0f, volcano.Height + 0.02f, 0f));
                DrawGlow(lavaDiskMesh, model, LavaColor, pulse: 0.15f, lavaTexture, LavaFlow);
            }

            gl.Disable(EnableCap.PolygonOffsetFill);

            foreach (Collectible orb in collectibles)
            {
                if (orb.IsCollected || orb.Kind != CollectibleKind.Energy)
                    continue;

                DrawGlow(orbMesh, Matrix4X4.CreateTranslation(orb.Position(time)), EnergyColor, pulse: 0.3f);
            }

            foreach (Projectile projectile in projectiles)
            {
                if (projectile.Kind != ProjectileKind.LavaBomb)
                    continue;

                DrawGlow(bombMesh, Matrix4X4.CreateTranslation(projectile.Position), LavaColor, pulse: 0.3f, lavaTexture, LavaFlow);
            }
        }

        /// <summary>A tuzlabdak (animalt lang) es a lavabombak fenyudvara, kamera fele forditott sprite-okkal.</summary>
        private void DrawSprites(Matrix4X4<float> view, Matrix4X4<float> projection)
        {
            spriteRenderer.Begin(view, projection);

            foreach (Projectile projectile in projectiles)
            {
                if (projectile.Kind is ProjectileKind.Fireball or ProjectileKind.EnemyFireball)
                {
                    int frame = SpriteSheet.FrameAt(projectile.Age, FireSheetFps, FireSheetFrames);
                    Vector4D<float> tint = projectile.Kind == ProjectileKind.Fireball ? White : EnemyFireTint;
                    spriteRenderer.Draw(fireSheetTexture, projectile.Position, FireballSpriteSize, frame, FireSheetGrid, tint);
                }
                else
                {
                    spriteRenderer.Draw(fireGlowTexture, projectile.Position, BombGlowSize, frame: 0, grid: 1, BombGlowColor);
                }
            }

            spriteRenderer.End();
        }

        /// <summary>
        /// Egy objektum a glow shaderrel. Az uNormal-t es az uViewPos-t szandekosan nem allitja:
        /// a glow.frag nem hasznalja oket, ezert a linker kidobhatja, es a SetUniform hibat jelezne.
        /// </summary>
        private void DrawGlow(Mesh mesh, Matrix4X4<float> model, Vector4D<float> color, float pulse,
            Texture? texture = null, Vector2D<float> flow = default)
        {
            glowShader.SetUniform("uModel", model);
            glowShader.SetUniform("uColor", color);
            glowShader.SetUniform("uPulse", pulse);
            glowShader.SetUniform("uFlow", flow);

            if (texture is not null)
            {
                texture.Bind(TextureUnit.Texture0);
                glowShader.SetUniform("uTexture", 0);
                glowShader.SetUniform("uHasTexture", 1);
            }
            else
            {
                glowShader.SetUniform("uHasTexture", 0);
            }

            mesh.Draw();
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
            ImGui.Text("A/D turn, W/S climb, Shift/Ctrl speed");
            ImGui.Text("Space breathe fire (1 energy), C camera");
            ImGui.Text("R restart (after game over), F1 hide");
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
            volcanoMesh.Dispose();
            lavaDiskMesh.Dispose();
            coinMesh.Dispose();
            orbMesh.Dispose();
            enemyMesh.Dispose();
            bombMesh.Dispose();
            enemyTexture.Dispose();
            fireSheetTexture.Dispose();
            fireGlowTexture.Dispose();
            spriteRenderer.Dispose();
            dragonTexture.Dispose();
            groundTexture.Dispose();
            rockTexture.Dispose();
            lavaTexture.Dispose();
            glowShader.Dispose();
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
