using System;

namespace RollingSky
{
    /// <summary>Koşu durumu (Godot sürümündeki GameManager autoload'ının karşılığı).</summary>
    public static class GameManager
    {
        public const float VictoryDistance = 1000f;
        public const int CoinScore = 50;

        public static int Score { get; private set; }
        public static int Coins { get; private set; }
        public static float Distance { get; private set; }
        public static float Speed { get; set; }
        /// <summary>Zorluk skor çarpanı: Kolay 1, Normal 1.5, Zor 2.</summary>
        public static float ScoreMultiplier = 1f;
        public static bool IsRunning { get; private set; }
        public static bool VictoryAnnounced { get; private set; }
        public static bool EndlessMode { get; set; }

        public static event Action<int> ScoreChanged;
        public static event Action<int> CoinsChanged;
        public static event Action<float> DistanceChanged;
        public static event Action VictoryReached;

        public static void ResetForRun()
        {
            Score = 0;
            Coins = 0;
            Distance = 0f;
            Speed = 0f;
            IsRunning = true;
            VictoryAnnounced = false;
            EndlessMode = false;
            ScoreChanged?.Invoke(Score);
            CoinsChanged?.Invoke(Coins);
            DistanceChanged?.Invoke(Distance);
        }

        public static void AddDistance(float delta)
        {
            if (delta <= 0f) return;
            Distance += delta;
            DistanceChanged?.Invoke(Distance);
            int newScore = (int)(Distance * 0.2f * ScoreMultiplier) + (int)System.Math.Round(Coins * CoinScore * ScoreMultiplier);
            if (newScore != Score)
            {
                Score = newScore;
                ScoreChanged?.Invoke(Score);
            }
            if (!EndlessMode && !VictoryAnnounced && Distance >= VictoryDistance)
            {
                VictoryAnnounced = true;
                VictoryReached?.Invoke();
            }
        }

        public static void AddCoin()
        {
            Coins += 1;
            Score += (int)System.Math.Round(CoinScore * ScoreMultiplier);
            CoinsChanged?.Invoke(Coins);
            ScoreChanged?.Invoke(Score);
        }
    }
}
