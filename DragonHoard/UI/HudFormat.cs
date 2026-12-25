namespace DragonHoard.UI
{
    /// <summary>A HUD szovegeinek formazasa (tisztan szamolo, tesztelheto resz).</summary>
    internal static class HudFormat
    {
        /// <summary>Hatralevo ido "m:ss" alakban, felfele kerekitve (59.99 -> "1:00"); negativra "0:00".</summary>
        public static string Time(float seconds)
        {
            // felfele kerekites: a "0:00" csak akkor latszik, amikor tenyleg lejart az ido
            int totalSeconds = seconds <= 0f ? 0 : (int)MathF.Ceiling(seconds);
            return $"{totalSeconds / 60}:{totalSeconds % 60:D2}";
        }
    }
}
