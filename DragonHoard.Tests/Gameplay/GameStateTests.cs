using DragonHoard.Gameplay;

namespace DragonHoard.Tests.Gameplay
{
    public class GameStateTests
    {
        private const float Epsilon = 1e-4f;

        private static void AssertStartState(GameState state)
        {
            Assert.Equal(0, state.Gold);
            Assert.Equal(GameState.MaxHealth, state.Health);
            Assert.Equal(0, state.Energy);
            Assert.Equal(GameState.TimeLimit, state.TimeLeft);
            Assert.Equal(GameStatus.Playing, state.Status);
            Assert.Equal(LossReason.None, state.LossReason);
        }

        private static GameState WonGame()
        {
            var state = new GameState();
            for (int i = 0; i < GameState.GoldTarget; i++)
                state.CollectGold();
            return state;
        }

        [Fact]
        public void NewGame_StartsPlaying()
        {
            AssertStartState(new GameState());
        }

        [Fact]
        public void Update_CountsDown_AndLosesWhenTimeRunsOut()
        {
            var state = new GameState();

            state.Update(30f);
            Assert.True(MathF.Abs(state.TimeLeft - 150f) < Epsilon);
            Assert.Equal(GameStatus.Playing, state.Status);

            state.Update(500f);
            Assert.Equal(0f, state.TimeLeft);
            Assert.Equal(GameStatus.Lost, state.Status);
            Assert.Equal(LossReason.TimeUp, state.LossReason);
        }

        [Fact]
        public void ReachingGoldTarget_Wins()
        {
            var state = new GameState();

            for (int i = 0; i < GameState.GoldTarget - 1; i++)
                state.CollectGold();
            Assert.Equal(GameStatus.Playing, state.Status);

            state.CollectGold();
            Assert.Equal(GameState.GoldTarget, state.Gold);
            Assert.Equal(GameStatus.Won, state.Status);
        }

        [Fact]
        public void TakeDamage_ToZero_Loses()
        {
            var state = new GameState();

            state.TakeDamage(-5f);
            Assert.Equal(100f, state.Health);

            state.TakeDamage(60f);
            Assert.Equal(40f, state.Health);
            Assert.Equal(GameStatus.Playing, state.Status);

            state.TakeDamage(60f);
            Assert.Equal(0f, state.Health);
            Assert.Equal(GameStatus.Lost, state.Status);
            Assert.Equal(LossReason.NoHealth, state.LossReason);
        }

        [Fact]
        public void Energy_IsCappedAtMax()
        {
            var state = new GameState();

            for (int i = 0; i < 5; i++)
                state.CollectEnergy();

            Assert.Equal(GameState.MaxEnergy, state.Energy);
        }

        [Fact]
        public void TryUseEnergy_NeedsEnergy()
        {
            var state = new GameState();

            Assert.False(state.TryUseEnergy());
            Assert.Equal(0, state.Energy);

            state.CollectEnergy();
            Assert.True(state.TryUseEnergy());
            Assert.Equal(0, state.Energy);
        }

        [Fact]
        public void FinishedGame_IsFrozen()
        {
            GameState state = WonGame();
            float timeLeft = state.TimeLeft;

            state.Update(10f);
            state.TakeDamage(50f);
            state.CollectGold();
            state.CollectEnergy();

            Assert.Equal(timeLeft, state.TimeLeft);
            Assert.Equal(GameState.MaxHealth, state.Health);
            Assert.Equal(GameState.GoldTarget, state.Gold);
            Assert.Equal(0, state.Energy);
            Assert.Equal(GameStatus.Won, state.Status);
        }

        [Fact]
        public void Reset_RestoresStartState()
        {
            var state = new GameState();
            state.CollectGold();
            state.CollectEnergy();
            state.TakeDamage(100f);

            state.Reset();

            AssertStartState(state);
        }
    }
}
