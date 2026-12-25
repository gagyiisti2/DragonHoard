using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    internal enum CollectibleKind
    {
        Gold,
        Energy,
    }

    /// <summary>
    /// Egy felveheto targy (aranyerme vagy energiagomb). Magatol mozog: a helye korul fel-le lebeg
    /// es forog. A mozgas az idonek tiszta fuggvenye, ezert nincs Update, es tesztelheto.
    /// </summary>
    internal sealed class Collectible(CollectibleKind kind, Vector3D<float> basePosition)
    {
        public const float BobAmplitude = 0.5f;  // ennyit lebeg fel es le
        public const float BobSpeed = 2f;        // rad/s
        public const float SpinSpeed = 2f;       // rad/s

        public CollectibleKind Kind { get; } = kind;

        public Vector3D<float> BasePosition { get; } = basePosition;

        public bool IsCollected { get; set; }

        /// <summary>Utkozesi sugar: az erme 1.0, a gomb 1.2.</summary>
        public float Radius => Kind == CollectibleKind.Gold ? 1.0f : 1.2f;

        /// <summary>A lebego targy helye az adott idopontban.</summary>
        public Vector3D<float> Position(float time)
        {
            // a fazis a helytol fugg, igy a targyak nem egyszerre emelkednek es sullyednek
            float phase = BasePosition.X * 0.37f + BasePosition.Z * 0.11f;
            float bob = BobAmplitude * MathF.Sin(BobSpeed * time + phase);
            return BasePosition + new Vector3D<float>(0f, bob, 0f);
        }

        /// <summary>A forgas szoge (radian) az adott idopontban.</summary>
        public float SpinAngle(float time) => SpinSpeed * time;
    }
}
