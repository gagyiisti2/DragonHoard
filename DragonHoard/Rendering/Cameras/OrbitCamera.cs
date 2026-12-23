using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    /// <summary>
    /// Egy cel pont korul kering (gombi koordinatakkal), mint a szeminariumi kamera, de
    ///   - a felfele irany mindig a vilag Y tengelye, es a pitch +-89 fokra korlatozott (nem fordul at a kep),
    ///   - a tavolsag [MinDistance, MaxDistance] kozott marad.
    /// A szogek radianban vannak.
    /// </summary>
    internal sealed class OrbitCamera : ICamera
    {
        public const float MaxPitch = 89f * MathF.PI / 180f;
        public const float MinDistance = 1f;
        public const float MaxDistance = 500f;

        private float distance;
        private float yaw;
        private float pitch;

        public OrbitCamera(Vector3D<float> target, float distance, float yaw, float pitch)
        {
            Target = target;
            this.distance = Math.Clamp(distance, MinDistance, MaxDistance);
            this.yaw = yaw;
            this.pitch = Math.Clamp(pitch, -MaxPitch, MaxPitch);
        }

        /// <summary>A pont, ami korul a kamera kering, es ahova nez.</summary>
        public Vector3D<float> Target { get; set; }

        public float Distance => distance;

        /// <summary>Vizszintes szog: 0 -> a cel +Z oldalan, PI/2 -> a +X oldalan.</summary>
        public float Yaw => yaw;

        /// <summary>Fuggoleges szog: pozitiv -> a cel folott.</summary>
        public float Pitch => pitch;

        public Vector3D<float> Position
        {
            get
            {
                float cosPitch = MathF.Cos(pitch);
                var direction = new Vector3D<float>(
                    cosPitch * MathF.Sin(yaw),
                    MathF.Sin(pitch),
                    cosPitch * MathF.Cos(yaw));

                return Target + direction * distance;
            }
        }

        public Matrix4X4<float> ViewMatrix => Matrix4X4.CreateLookAt(Position, Target, Vector3D<float>.UnitY);

        public void Rotate(float deltaYaw, float deltaPitch)
        {
            // a yaw-t 0..2PI kozott tartjuk, hogy hosszu forgatasnal se nojon a vegtelensegig
            yaw = (yaw + deltaYaw) % (2f * MathF.PI);
            pitch = Math.Clamp(pitch + deltaPitch, -MaxPitch, MaxPitch);
        }

        /// <summary>factor &lt; 1: kozelebb, factor &gt; 1: tavolabb.</summary>
        public void Zoom(float factor)
        {
            distance = Math.Clamp(distance * factor, MinDistance, MaxDistance);
        }
    }
}
