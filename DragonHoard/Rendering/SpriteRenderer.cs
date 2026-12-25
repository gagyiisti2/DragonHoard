using DragonHoard.Assets;
using Silk.NET.Maths;
using Silk.NET.OpenGL;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// Kamera fele fordulo, additivan kevert sprite-ok (tuz, fenyudvar) rajzolasa.
    /// Hasznalat: Begin, tobb Draw, End. Az atlatszatlan objektumok es a skybox UTAN kell rajzolni,
    /// mert a sprite nem ir a melysegpufferbe (kulonben a skybox felulirna).
    /// </summary>
    internal sealed class SpriteRenderer : IDisposable
    {
        private readonly GL gl;
        private readonly ShaderProgram shader;
        private readonly Mesh quad;
        private bool disposed;

        public SpriteRenderer(GL gl, ResourceLoader loader)
        {
            this.gl = gl;
            shader = ShaderProgram.FromResources(gl, loader, "Shaders/sprite.vert", "Shaders/sprite.frag");
            quad = new Mesh(gl, Primitives.Quad());
        }

        public void Begin(Matrix4X4<float> view, Matrix4X4<float> projection)
        {
            shader.Use();
            shader.SetUniform("uView", view);
            shader.SetUniform("uProjection", projection);
            shader.SetUniform("uTexture", 0);

            // additiv keveres: a sprite fenye hozzaadodik a mogotte levo szinhez (a tuz "vilagit"),
            // ezert a sorrendjuk sem szamit
            gl.Enable(EnableCap.Blend);
            gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One);

            // a melysegtesztet megtartjuk (a hegy eltakarja), de nem irunk bele (atlatszo)
            gl.DepthMask(false);
            gl.Disable(EnableCap.CullFace);
        }

        public void Draw(Texture texture, Vector3D<float> center, float size, int frame, int grid, Vector4D<float> color)
        {
            texture.Bind(TextureUnit.Texture0);
            shader.SetUniform("uCenter", center);
            shader.SetUniform("uSize", size);
            shader.SetUniform("uFrame", frame);
            shader.SetUniform("uGrid", grid);
            shader.SetUniform("uColor", color);

            quad.Draw();
        }

        /// <summary>Visszaallitja az alapallapotot (keveres ki, melysegiras be, hatlap-eldobas be).</summary>
        public void End()
        {
            gl.DepthMask(true);
            gl.Disable(EnableCap.Blend);
            gl.Enable(EnableCap.CullFace);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            quad.Dispose();
            shader.Dispose();
            disposed = true;
        }
    }
}
