using System.Numerics;
using DragonHoard.Gameplay;
using ImGuiNET;

namespace DragonHoard.UI
{
    /// <summary>
    /// A jatekos kijelzoje (ImGui): bal felul az arany, eletero, energia es ido, a jatek vegen
    /// kozepen a gyozelem / vereseg felirata. Csak kirajzol, a jatekallapotot nem modositja.
    /// </summary>
    internal static class Hud
    {
        private const float LowHealth = 30f;
        private const float BarWidth = 200f;

        private static readonly Vector4 GoldText = new(1f, 0.8f, 0.25f, 1f);
        private static readonly Vector4 DangerRed = new(1f, 0.2f, 0.1f, 1f);
        private static readonly Vector4 LowHealthBar = new(0.85f, 0.15f, 0.1f, 1f);

        // a HUD ne vegye el az egeret es a billentyuzetet, es ne lehessen elmozditani
        private const ImGuiWindowFlags OverlayFlags =
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.AlwaysAutoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoInputs;

        public static void Draw(GameState state, bool inLava)
        {
            DrawStatusPanel(state, inLava);

            if (state.Status != GameStatus.Playing)
                DrawEndScreen(state);
        }

        private static void DrawStatusPanel(GameState state, bool inLava)
        {
            ImGui.SetNextWindowPos(new Vector2(10f, 10f));
            ImGui.SetNextWindowBgAlpha(0.35f);
            ImGui.Begin("##hud", OverlayFlags);

            ImGui.TextColored(GoldText, $"Gold   {state.Gold} / {GameState.GoldTarget}");
            ImGui.ProgressBar((float)state.Gold / GameState.GoldTarget, new Vector2(BarWidth, 0f), "");

            ImGui.Text("Health");
            bool lowHealth = state.Health < LowHealth;
            if (lowHealth)
                ImGui.PushStyleColor(ImGuiCol.PlotHistogram, LowHealthBar);
            ImGui.ProgressBar(state.Health / GameState.MaxHealth, new Vector2(BarWidth, 0f), $"{state.Health:F0}");
            if (lowHealth)
                ImGui.PopStyleColor();

            ImGui.Text($"Energy {state.Energy} / {GameState.MaxEnergy}");
            ImGui.Text($"Time   {HudFormat.Time(state.TimeLeft)}");

            if (inLava)
                ImGui.TextColored(DangerRed, "LAVA!");

            ImGui.TextDisabled("Space: breathe fire (1 energy)");
            ImGui.TextDisabled("F1: controls");
            ImGui.End();
        }

        private static void DrawEndScreen(GameState state)
        {
            // a kepernyo kozepe (az ImGui sajat, logikai meretet hasznaljuk, nem a framebuffert)
            Vector2 display = ImGui.GetIO().DisplaySize;
            ImGui.SetNextWindowPos(display * 0.5f, ImGuiCond.Always, new Vector2(0.5f, 0.5f));
            ImGui.SetNextWindowBgAlpha(0.6f);
            ImGui.Begin("##end", OverlayFlags);

            ImGui.SetWindowFontScale(2.5f);
            if (state.Status == GameStatus.Won)
                ImGui.TextColored(GoldText, "YOU WIN!");
            else
                ImGui.TextColored(DangerRed, "GAME OVER");

            ImGui.SetWindowFontScale(1.2f);
            if (state.Status == GameStatus.Won)
                ImGui.Text($"{state.Gold} gold with {HudFormat.Time(state.TimeLeft)} left");
            else
                ImGui.Text(state.LossReason == LossReason.TimeUp ? "Time is up" : "Your dragon fell");

            ImGui.Text("Press R to play again");
            ImGui.End();
        }
    }
}
