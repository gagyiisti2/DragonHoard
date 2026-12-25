using Silk.NET.Maths;

namespace DragonHoard.Gameplay
{
    /// <summary>
    /// Egy jatekbeli objektum helye es iranya. Szogek radianban:
    ///   Yaw   - fordulas a fuggoleges (Y) tengely korul; 0-nal +Z fele nez, pi/2-nel +X fele
    ///   Pitch - bolintas; pozitiv = orr fel
    ///   Roll  - doles a sajat elore-tengely korul (kanyarban); csak a megjeleneshez
    /// Osztaly (nem struct), mert a kamerak ugyanarra a peldanyra hivatkoznak.
    /// </summary>
    internal sealed class Transform
    {
        public Vector3D<float> Position { get; set; }
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public float Roll { get; set; }
        public float Scale { get; set; } = 1f;

        /// <summary>Az egysegnyi hosszu "elore" irany (a dolest nem befolyasolja).</summary>
        public Vector3D<float> Forward
        {
            get
            {
                // gombi koordinatak: a yaw a vizszintes iranyt, a pitch az emelkedest adja
                float cosPitch = MathF.Cos(Pitch);
                return new Vector3D<float>(MathF.Sin(Yaw) * cosPitch, MathF.Sin(Pitch), MathF.Cos(Yaw) * cosPitch);
            }
        }

        /// <summary>
        /// Modellmatrix (sorvektoros, balrol jobbra hat): Scale * Roll * Pitch * Yaw * Translation.
        /// </summary>
        /// <remarks>
        /// A Silk RotationX(+szog) sorvektorosan a +Z-t lefele forgatja, nekunk a pozitiv pitch "orr fel",
        /// ezert -Pitch. A Roll a sajat +Z tengely korul dont (elotte, amig a modell meg alapiranyban all).
        /// </remarks>
        public Matrix4X4<float> ModelMatrix =>
            Matrix4X4.CreateScale(Scale)
            * Matrix4X4.CreateRotationZ(Roll)
            * Matrix4X4.CreateRotationX(-Pitch)
            * Matrix4X4.CreateRotationY(Yaw)
            * Matrix4X4.CreateTranslation(Position);
    }
}
