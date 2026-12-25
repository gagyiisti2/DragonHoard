namespace DragonHoard.Gameplay
{
    /// <summary>
    /// Egy kepkocka iranyitasa, mindegyik -1..1 kozott:
    ///   Turn     - +1 jobbra (D), -1 balra (A)
    ///   Climb    - +1 emelkedes (W), -1 sullyedes (S)
    ///   Throttle - +1 gyorsitas (Shift), -1 lassitas (Ctrl)
    /// </summary>
    internal readonly record struct FlightInput(float Turn, float Climb, float Throttle);
}
