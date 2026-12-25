using DragonHoard.Assets;
using Silk.NET.Maths;
using Silk.NET.OpenGL;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// Egy leforditott es linkelt shaderprogram (vertex + fragment), uniform-beallitokkal.
    /// FONTOS: a SetUniform az eppen hasznalt programra hat, ezert elotte Use() kell.
    /// </summary>
    internal sealed class ShaderProgram : IDisposable
    {
        private readonly GL gl;
        private readonly uint handle;

        // a GetUniformLocation lassu (szoveges kereses a GPU-meghajtoban), ezert nevenkent egyszer kerdezzuk le
        private readonly Dictionary<string, int> uniformLocations = new();

        private bool disposed;

        public ShaderProgram(GL gl, string vertexSource, string fragmentSource)
        {
            this.gl = gl;

            uint vertexShader = Compile(ShaderType.VertexShader, vertexSource, "Vertex");
            uint fragmentShader;
            try
            {
                fragmentShader = Compile(ShaderType.FragmentShader, fragmentSource, "Fragment");
            }
            catch
            {
                gl.DeleteShader(vertexShader);
                throw;
            }

            handle = gl.CreateProgram();
            gl.AttachShader(handle, vertexShader);
            gl.AttachShader(handle, fragmentShader);
            gl.LinkProgram(handle);

            // linkeles utan a kulon shader-objektumokra mar nincs szukseg
            gl.DetachShader(handle, vertexShader);
            gl.DetachShader(handle, fragmentShader);
            gl.DeleteShader(vertexShader);
            gl.DeleteShader(fragmentShader);

            gl.GetProgram(handle, GLEnum.LinkStatus, out int linkStatus);
            if (linkStatus == 0)
            {
                string log = gl.GetProgramInfoLog(handle);
                gl.DeleteProgram(handle);
                throw new InvalidOperationException("Shader program failed to link: " + log);
            }
        }

        /// <summary>
        /// Shaderprogram a beagyazott .vert es .frag fajlokbol, pl. ("Shaders/lit.vert", "Shaders/lit.frag").
        /// </summary>
        public static ShaderProgram FromResources(GL gl, ResourceLoader loader, string vertexPath, string fragmentPath)
        {
            return new ShaderProgram(gl, loader.ReadText(vertexPath), loader.ReadText(fragmentPath));
        }

        public void Use()
        {
            gl.UseProgram(handle);
        }

        public void SetUniform(string name, int value)
        {
            gl.Uniform1(GetLocation(name), value);
        }

        public void SetUniform(string name, float value)
        {
            gl.Uniform1(GetLocation(name), value);
        }

        public void SetUniform(string name, Vector2D<float> value)
        {
            gl.Uniform2(GetLocation(name), value.X, value.Y);
        }

        public void SetUniform(string name, Vector3D<float> value)
        {
            gl.Uniform3(GetLocation(name), value.X, value.Y, value.Z);
        }

        public void SetUniform(string name, Vector4D<float> value)
        {
            gl.Uniform4(GetLocation(name), value.X, value.Y, value.Z, value.W);
        }

        public unsafe void SetUniform(string name, Matrix4X4<float> value)
        {
            gl.UniformMatrix4(GetLocation(name), 1, false, (float*)&value);
        }

        public unsafe void SetUniform(string name, Matrix3X3<float> value)
        {
            gl.UniformMatrix3(GetLocation(name), 1, false, (float*)&value);
        }

        private int GetLocation(string name)
        {
            if (!uniformLocations.TryGetValue(name, out int location))
            {
                location = gl.GetUniformLocation(handle, name);
                if (location == -1)
                {
                    throw new InvalidOperationException(
                        $"Uniform '{name}' not found in shader program (misspelled, or unused and removed by the GLSL compiler).");
                }

                uniformLocations[name] = location;
            }

            return location;
        }

        private uint Compile(ShaderType type, string source, string label)
        {
            uint shader = gl.CreateShader(type);
            gl.ShaderSource(shader, source);
            gl.CompileShader(shader);

            gl.GetShader(shader, ShaderParameterName.CompileStatus, out int compileStatus);
            if (compileStatus != (int)GLEnum.True)
            {
                string log = gl.GetShaderInfoLog(shader);
                gl.DeleteShader(shader);
                throw new InvalidOperationException($"{label} shader failed to compile: {log}");
            }

            return shader;
        }

        public void Dispose()
        {
            if (disposed)
                return;

            gl.DeleteProgram(handle);
            disposed = true;
        }
    }
}
