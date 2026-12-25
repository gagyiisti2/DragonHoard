using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    /// <summary>
    /// Belso nezet: a sarkany feje elott ul, es arra nez, amerre a sarkany repul.
    /// A normalizalt (6 egyseg szarnyfesztavolsagu) sarkany szeme kb. (0; 0.45; 1.6)-nal van.
    /// </summary>
    internal sealed class FirstPersonCamera : ICamera
    {
        public const float HeadForward = 1.8f;
        public const float HeadUp = 0.5f;

        public Vector3D<float> Position { get; private set; }

        private Vector3D<float> forward = Vector3D<float>.UnitZ;

        public Matrix4X4<float> ViewMatrix => Matrix4X4.CreateLookAt(Position, Position + forward, Vector3D<float>.UnitY);

        public void Follow(Transform target)
        {
            forward = target.Forward;
            Position = target.Position + forward * HeadForward + new Vector3D<float>(0f, HeadUp, 0f);
        }
    }
}
