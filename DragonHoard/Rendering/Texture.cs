using DragonHoard.Assets;
using Silk.NET.OpenGL;
using StbImageSharp;

namespace DragonHoard.Rendering
{
    /// <param name="Repeat">true: a textura ismetlodik (pl. talaj); false: a szelen megall (pl. skybox)</param>
    /// <param name="Mipmaps">true: kicsinyitett valtozatok a tavoli feluletekhez (nem villodzik)</param>
    internal sealed record TextureOptions(bool Repeat = true, bool Mipmaps = true);

    /// <summary>
    /// Egy GPU-ra toltott 2D textura. A kep RGBA-ban, fuggoleges tukrozes nelkul toltodik be:
    /// v = 0 a kep teteje (mint a szeminariumban).
    /// </summary>
    internal sealed class Texture : IDisposable
    {
        private readonly GL gl;
        private readonly uint handle;
        private bool disposed;

        private Texture(GL gl, ImageResult image, TextureOptions options)
        {
            this.gl = gl;
            Width = image.Width;
            Height = image.Height;

            handle = gl.GenTexture();
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, handle);

            gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)image.Width, (uint)image.Height, 0,
                PixelFormat.Rgba, PixelType.UnsignedByte, (ReadOnlySpan<byte>)image.Data.AsSpan());

            int wrap = (int)(options.Repeat ? TextureWrapMode.Repeat : TextureWrapMode.ClampToEdge);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, wrap);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, wrap);

            // Linear: szomszedos texelek keverese (sima kep); a szeminarium Nearest-je pixeles volt
            int minFilter = (int)(options.Mipmaps ? TextureMinFilter.LinearMipmapLinear : TextureMinFilter.Linear);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, minFilter);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);

            if (options.Mipmaps)
            {
                gl.GenerateMipmap(TextureTarget.Texture2D);
            }

            gl.BindTexture(TextureTarget.Texture2D, 0);
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>
        /// Textura egy beagyazott kepfajlbol, pl. "Resources/Skybox/skybox.png".
        /// </summary>
        public static Texture FromResource(GL gl, ResourceLoader loader, string path, TextureOptions? options = null)
        {
            using Stream stream = loader.OpenStream(path);
            ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
            return new Texture(gl, image, options ?? new TextureOptions());
        }

        /// <summary>
        /// A textura bekotese egy texturaegysegre; a shaderben a sampler uniform erteke ennek a sorszama.
        /// </summary>
        public void Bind(TextureUnit unit = TextureUnit.Texture0)
        {
            gl.ActiveTexture(unit);
            gl.BindTexture(TextureTarget.Texture2D, handle);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            gl.DeleteTexture(handle);
            disposed = true;
        }
    }
}
