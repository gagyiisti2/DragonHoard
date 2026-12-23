using DragonHoard.Assets;
using Silk.NET.Maths;
using Silk.NET.OpenGL;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// Az egbolt: egy belulrol latott, texturazott kocka, sajat shaderrel.
    /// A jelenet UTAN kell rajzolni: a shader .xyww tukkje miatt a melysege 1 (a legtavolabbi),
    /// igy csak ott jelenik meg, ahol semmi mas nincs, es a takart pixelekre nem fut le a fragment shader.
    /// </summary>
    internal sealed class Skybox : IDisposable
    {
        private readonly Texture texture;
        private readonly Mesh mesh;
        private readonly ShaderProgram shader;

        public Skybox(GL gl, ResourceLoader loader, string texturePath)
        {
            // ClampToEdge es mipmap nelkul: a kereszt-kep cellai ne keveredjenek
            texture = Texture.FromResource(gl, loader, texturePath, new TextureOptions(Repeat: false, Mipmaps: false));
            mesh = new Mesh(gl, SkyboxGeometry.Create(texture.Width, texture.Height));
            shader = ShaderProgram.FromResources(gl, loader, "Shaders/skybox.vert", "Shaders/skybox.frag");
        }

        /// <param name="view">eltolas NELKULI nezetmatrix (CameraMath.WithoutTranslation)</param>
        public void Draw(Matrix4X4<float> view, Matrix4X4<float> projection)
        {
            shader.Use();
            shader.SetUniform("uView", view);
            shader.SetUniform("uProjection", projection);
            shader.SetUniform("uSkybox", 0); // a 0-s texturaegyseg

            texture.Bind(TextureUnit.Texture0);
            mesh.Draw();
        }

        public void Dispose()
        {
            shader.Dispose();
            mesh.Dispose();
            texture.Dispose();
        }
    }
}
