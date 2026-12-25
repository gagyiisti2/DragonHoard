using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    /// <summary>
    /// Minden kamera kozos felulete: honnan nez (a fenyszamitashoz kell) es a nezetmatrix.
    /// Megvalositja: ThirdPersonCamera es FirstPersonCamera (a jatekban, C-vel valthato), OrbitCamera (tesztelt, tartalek).
    /// </summary>
    internal interface ICamera
    {
        Vector3D<float> Position { get; }

        Matrix4X4<float> ViewMatrix { get; }
    }
}
