using DragonHoard.Gameplay;
using Silk.NET.Maths;

namespace DragonHoard.Rendering.Cameras
{
    /// <summary>
    /// Koveto kamera: a sarkany mogott es folott, simitva megy utana, es kicsit a sarkany ele nez.
    /// A helyet csak a yaw-bol szamolja (a pitch-bol nem), hogy bolintaskor ne bukfencezzen a kamera.
    /// </summary>
    internal sealed class ThirdPersonCamera : ICamera
    {
        public const float Distance = 12f;   // ennyivel a sarkany mogott
        public const float Height = 4f;      // ennyivel a sarkany folott
        public const float LookAhead = 4f;   // ennyivel a sarkany ele nez
        public const float Smoothing = 5f;   // a kozelites gyorsasaga (1/s)

        public Vector3D<float> Position { get; private set; }

        public Vector3D<float> Target { get; private set; }

        public Matrix4X4<float> ViewMatrix => Matrix4X4.CreateLookAt(Position, Target, Vector3D<float>.UnitY);

        /// <summary>Ahol a kamera lenne, ha azonnal kovetne a sarkanyt.</summary>
        public static Vector3D<float> DesiredPosition(Transform target)
        {
            // csak a vizszintes elore irany (yaw), hogy a bolintas ne vigye a kamerat a sarkany ala/fole
            var flatForward = new Vector3D<float>(MathF.Sin(target.Yaw), 0f, MathF.Cos(target.Yaw));
            return target.Position - flatForward * Distance + new Vector3D<float>(0f, Height, 0f);
        }

        /// <summary>Azonnal a kivant helyre ugrik (indulaskor, hogy ne "repuljon be" a kamera).</summary>
        public void Snap(Transform target)
        {
            Position = DesiredPosition(target);
            Target = LookTarget(target);
        }

        /// <summary>Simitott kovetes: a kivant helyhez kepesti tavolsag egy resze kepkockankent eltunik.</summary>
        public void Follow(Transform target, float dt)
        {
            // 1 - e^(-k*dt): kepkockaszamtol fuggetlen simitas; dt = 0-nal 0 (nem mozdul), nagy dt-nel 1 (odaer)
            float blend = 1f - MathF.Exp(-Smoothing * dt);
            Position += (DesiredPosition(target) - Position) * blend;

            // a nezesi cel nem simitott: igy a sarkany mindig a kep kozepe kozeleben marad
            Target = LookTarget(target);
        }

        private static Vector3D<float> LookTarget(Transform target) =>
            target.Position + target.Forward * LookAhead;
    }
}
