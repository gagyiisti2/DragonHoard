using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// Arcade repulesmodell: a sarkany mindig elore repul a sajat sebessegevel; a bemenet a
    /// fordulast, a bolintast es a sebesseget valtoztatja. Tisztan szamolo kod (GL nelkul), tesztelheto.
    /// </summary>
    internal sealed class FlightController
    {
        public const float MinSpeed = 4f;
        public const float CruiseSpeed = 10f;
        public const float MaxSpeed = 25f;
        public const float Acceleration = 8f;              // egyseg / s^2

        public const float TurnRate = MathF.PI / 2f;       // 90 fok / s
        public const float PitchRate = MathF.PI / 3f;      // 60 fok / s
        public const float MaxPitch = MathF.PI / 3f;       // +-60 fok
        public const float PitchReturnRate = MathF.PI / 4f; // bemenet nelkul ennyivel all vissza vizszintesbe

        public const float MaxBank = MathF.PI / 6f;        // 30 fok doles teljes kanyarban
        public const float BankResponse = 4f;              // a doles kozelitesenek gyorsasaga (1/s)

        public const float MinAltitude = 1.5f;

        public float Speed { get; private set; } = CruiseSpeed;

        public void Update(Transform transform, FlightInput input, float dt)
        {
            // a bemenet -1..1 kozott (egy hibas vagy tulvezerelt ertek se gyorsitson jobban)
            float turn = Math.Clamp(input.Turn, -1f, 1f);
            float climb = Math.Clamp(input.Climb, -1f, 1f);
            float throttle = Math.Clamp(input.Throttle, -1f, 1f);

            Speed = Math.Clamp(Speed + throttle * Acceleration * dt, MinSpeed, MaxSpeed);

            // +Z fele nezve a jobbra a -X: jobbra kanyarodaskor a yaw csokken
            transform.Yaw -= turn * TurnRate * dt;

            transform.Pitch = Math.Clamp(NextPitch(transform.Pitch, climb, dt), -MaxPitch, MaxPitch);

            // a doles exponencialisan kozelit a celhoz (1 - e^(-k*dt)): sima, es nagy dt-nel sem lendul tul;
            // pozitiv roll a bal (+X) szarnyat emeli, tehat jobbra kanyarban a jobb szarny lefele dol
            float targetRoll = turn * MaxBank;
            transform.Roll += (targetRoll - transform.Roll) * (1f - MathF.Exp(-BankResponse * dt));

            Vector3D<float> position = transform.Position + transform.Forward * (Speed * dt);
            if (position.Y < MinAltitude)
                position.Y = MinAltitude;
            transform.Position = position;
        }

        /// <summary>
        /// Bemenettel a pitch a PitchRate-tel valtozik; bemenet nelkul a vizszintes (0) fele all vissza,
        /// de nem lendul at rajta.
        /// </summary>
        private static float NextPitch(float pitch, float climb, float dt)
        {
            if (climb != 0f)
                return pitch + climb * PitchRate * dt;

            float step = PitchReturnRate * dt;
            return pitch > 0f
                ? MathF.Max(0f, pitch - step)
                : MathF.Min(0f, pitch + step);
        }
    }
}
