using Silk.NET.OpenGL;
using System;
using System.Collections.Generic;
using System.Text;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// GPU-ra feltoltott mesh: VAO + csucsbuffer + indexbuffer.
    /// Attributumok: 0 = pozicio, 1 = normal, 2 = textura-koordinata.
    /// </summary>
    internal sealed class Mesh : IDisposable
    {
        private readonly GL gl;
        private readonly uint vao;
        private readonly uint vertexBuffer;
        private readonly uint indexBuffer;
        private readonly uint indexCount;
        private bool disposed;

        public unsafe Mesh(GL gl, MeshData data)
        {
            this.gl= gl;
            indexCount = (uint)data.Indices.Length;

            vao = gl.GenVertexArray();
            gl.BindVertexArray(vao);

            vertexBuffer = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ArrayBuffer, vertexBuffer);
            gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)data.Vertices.AsSpan(), GLEnum.StaticDraw);

            const uint stride = MeshData.FloatsPerVertex * sizeof(float); 

            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, (void*)0);
            gl.EnableVertexAttribArray(0);

            gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, (void*)(3 * sizeof(float)));
            gl.EnableVertexAttribArray(1);

            gl.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, (void*)(6 * sizeof(float)));
            gl.EnableVertexAttribArray(2);

            indexBuffer = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ElementArrayBuffer, indexBuffer);
            gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)data.Indices.AsSpan(), GLEnum.StaticDraw);

            // eloszor a VAO-t engedjuk el, igy az index buffer kotese benne marad a VAO-ban
            gl.BindVertexArray(0);
            gl.BindBuffer(GLEnum.ArrayBuffer, 0);
            gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
        }

        public unsafe void Draw()
        {
            gl.BindVertexArray(vao);
            gl.DrawElements(PrimitiveType.Triangles, indexCount, DrawElementsType.UnsignedInt, null);
            gl.BindVertexArray(0);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            gl.DeleteBuffer(vertexBuffer);
            gl.DeleteBuffer(indexBuffer);
            gl.DeleteVertexArray(vao);
            disposed = true;
        }
    }
}
