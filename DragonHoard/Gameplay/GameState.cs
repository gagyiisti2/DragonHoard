namespace DragonHoard.Gameplay
{
    internal enum GameStatus
    {
        Playing,
        Won,
        Lost,
    }

    internal enum LossReason
    {
        None,
        TimeUp,
        NoHealth,
    }

    /// <summary>
    /// Egy jatek allapota: arany, eletero, energia, hatralevo ido, es hogy all a jatek.
    /// A jatek vege (gyozelem vagy vereseg) utan semmi sem valtozik, amig nincs Reset.
    /// </summary>
    internal sealed class GameState
    {
        public const int GoldTarget = 15;
        public const float TimeLimit = 180f;   // masodperc
        public const float MaxHealth = 100f;
        public const int MaxEnergy = 3;

        public GameState()
        {
            Reset();
        }

        public int Gold { get; private set; }
        public float Health { get; private set; }
        public int Energy { get; private set; }
        public float TimeLeft { get; private set; }
        public GameStatus Status { get; private set; }
        public LossReason LossReason { get; private set; }

        /// <summary>Az ido fogy; ha elfogy, a jatek elveszett.</summary>
        public void Update(float dt)
        {
            if (Status != GameStatus.Playing)
                return;

            TimeLeft = MathF.Max(0f, TimeLeft - dt);
            if (TimeLeft == 0f)
                Lose(LossReason.TimeUp);
        }

        /// <summary>Egy aranyerme; a celszamnal a jatek megnyerve.</summary>
        public void CollectGold()
        {
            if (Status != GameStatus.Playing)
                return;

            Gold++;
            if (Gold >= GoldTarget)
                Status = GameStatus.Won;
        }

        /// <summary>Egy energiagomb (legfeljebb MaxEnergy).</summary>
        public void CollectEnergy()
        {
            if (Status != GameStatus.Playing)
                return;

            Energy = Math.Min(Energy + 1, MaxEnergy);
        }

        /// <summary>Egy energia elhasznalasa (tuzokadas); csak ha van energia es a jatek fut.</summary>
        public bool TryUseEnergy()
        {
            if (Status != GameStatus.Playing || Energy <= 0)
                return false;

            Energy--;
            return true;
        }

        /// <summary>Sebzes; 0 eleteronel a jatek elveszett. Nem pozitiv ertek nem csinal semmit.</summary>
        public void TakeDamage(float amount)
        {
            // a negativ "sebzes" nem gyogyit: arra kulon metodus kellene
            if (Status != GameStatus.Playing || amount <= 0f)
                return;

            Health = MathF.Max(0f, Health - amount);
            if (Health == 0f)
                Lose(LossReason.NoHealth);
        }

        /// <summary>Uj jatek: minden a kezdoertekre.</summary>
        public void Reset()
        {
            Gold = 0;
            Health = MaxHealth;
            Energy = 0;
            TimeLeft = TimeLimit;
            Status = GameStatus.Playing;
            LossReason = LossReason.None;
        }

        private void Lose(LossReason reason)
        {
            Status = GameStatus.Lost;
            LossReason = reason;
        }
    }
}
