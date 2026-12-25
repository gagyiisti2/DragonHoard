namespace DragonHoard.Rendering
{
    /// <summary>
    /// Animalt sprite-lap (pl. 5x5 kepkocka egy kepen): melyik kepkocka latszik egy adott eletkornal.
    /// Tisztan szamolo resz; az uv-t a sprite.vert szamolja a kepkocka sorszamabol.
    /// </summary>
    internal static class SpriteSheet
    {
        /// <summary>floor(age * fps) mod frameCount; negativ korra 0.</summary>
        public static int FrameAt(float age, float framesPerSecond, int frameCount)
        {
            if (age <= 0f || frameCount <= 0)
                return 0;

            // az utolso kepkocka utan elolrol kezdi (folyamatosan lobogo lang)
            return (int)MathF.Floor(age * framesPerSecond) % frameCount;
        }
    }
}
