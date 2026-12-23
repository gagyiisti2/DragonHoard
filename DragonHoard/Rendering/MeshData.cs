using System;
using System.Collections.Generic;
using System.Text;

namespace DragonHoard.Rendering
{
    /// <summary>
    /// Egy mesh adatai a memoriaban
    /// Csucsonkent 8 float: 3 pozicio, 3 normal poz, 2 textura koordinata
    /// </summary>
    internal sealed record MeshData(float[] Vertices, uint[] Indices)
    {
        public const int FloatsPerVertex = 8;

        public int VertexCount => Vertices.Length / FloatsPerVertex;
    }
}
