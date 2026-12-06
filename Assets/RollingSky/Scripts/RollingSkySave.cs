using System;
using UnityEngine;

namespace RollingSky
{
    /// <summary>Yüksek skor + oyuncu adı kaydı (PlayerPrefs).</summary>
    public static class RollingSkySave
    {
        const string K_Name = "rs_player_name";
        const string K_High = "rs_high_score";
        const string K_BestDist = "rs_best_distance";
        const string K_Victories = "rs_victories";
        const string K_Games = "rs_games_played";

        public static event Action RecordsChanged;

        static bool _loaded;
        static string _playerName = "Oyuncu";
        static int _highScore;
        static float _bestDistance;
        static int _victories;
        static int _gamesPlayed;

        public static string PlayerName { get { Ensure(); return _playerName; } }
        public static int HighScore { get { Ensure(); return _highScore; } }
        public static float BestDistance { get { Ensure(); return _bestDistance; } }
        public static int Victories { get { Ensure(); return _victories; } }
        public static int GamesPlayed { get { Ensure(); return _gamesPlayed; } }

        static void Ensure()
        {
            if (_loaded) return;
            _loaded = true;
            _playerName = PlayerPrefs.GetString(K_Name, "Oyuncu");
            _highScore = PlayerPrefs.GetInt(K_High, 0);
            _bestDistance = PlayerPrefs.GetFloat(K_BestDist, 0f);
            _victories = PlayerPrefs.GetInt(K_Victories, 0);
            _gamesPlayed = PlayerPrefs.GetInt(K_Games, 0);
        }

        static void Persist()
        {
            Ensure();
            PlayerPrefs.SetString(K_Name, _playerName);
            PlayerPrefs.SetInt(K_High, _highScore);
            PlayerPrefs.SetFloat(K_BestDist, _bestDistance);
            PlayerPrefs.SetInt(K_Victories, _victories);
            PlayerPrefs.SetInt(K_Games, _gamesPlayed);
            PlayerPrefs.Save();
            RecordsChanged?.Invoke();
        }

        public static void SetPlayerName(string newName)
        {
            Ensure();
            string cleaned = string.IsNullOrWhiteSpace(newName) ? "Oyuncu" : newName.Trim();
            _playerName = cleaned;
            Persist();
        }

        /// <summary>Koşuyu kaydeder; true dönerse yeni yüksek skor kırılmıştır.</summary>
        public static bool SubmitRun(int score, float distance, bool isVictory)
        {
            Ensure();
            _gamesPlayed += 1;
            bool isNew = score > _highScore;
            if (isNew) _highScore = score;
            if (distance > _bestDistance) _bestDistance = distance;
            if (isVictory) _victories += 1;
            Persist();
            return isNew;
        }
    }
}
