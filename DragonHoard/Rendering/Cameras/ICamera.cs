using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    /// <summary>
    /// Minden kamera kozos felulete: honnan nez (a fenyszamitashoz kell) es a nezetmatrix.
    /// A 2. fazisban ide jonnek a sarkanyt koveto kamerak is.
    /// </summary>
    internal interface ICamera
    {
        Vector3D<float> Position { get; }

        Matrix4X4<float> ViewMatrix { get; }
    }
}
