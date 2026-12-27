using System;
using UnityEngine;

namespace RollingSky
{
    /// <summary>Kalıcı ayarlar (PlayerPrefs). Godot sürümündeki settings.cfg karşılığı.</summary>
    public static class RollingSkySettings
    {
        const string K_SfxEnabled = "rs_sfx_enabled";
        const string K_MusicEnabled = "rs_music_enabled";
        const string K_Vibration = "rs_vibration_enabled";
        const string K_SfxVolume = "rs_sfx_volume";
        const string K_MusicVolume = "rs_music_volume";
        const string K_Difficulty = "rs_difficulty";
        const string K_BallSkin = "rs_ball_skin";

        public static event Action Changed;

        public static bool SfxEnabled { get { return PlayerPrefs.GetInt(K_SfxEnabled, 1) == 1; } }
        public static bool MusicEnabled { get { return PlayerPrefs.GetInt(K_MusicEnabled, 1) == 1; } }
        public static bool VibrationEnabled { get { return PlayerPrefs.GetInt(K_Vibration, 1) == 1; } }
        public static float SfxVolume { get { return PlayerPrefs.GetFloat(K_SfxVolume, 0.9f); } }
        public static float MusicVolume { get { return PlayerPrefs.GetFloat(K_MusicVolume, 0.7f); } }
        /// <summary>Zorluk: 0=Kolay, 1=Normal (varsayılan), 2=Zor.</summary>
        public static int Difficulty { get { return Mathf.Clamp(PlayerPrefs.GetInt(K_Difficulty, 1), 0, 2); } }
        /// <summary>Top kaplaması (skin) indeksi.</summary>
        public static int BallSkin { get { return Mathf.Clamp(PlayerPrefs.GetInt(K_BallSkin, 0), 0, 3); } }

        static void Save() { PlayerPrefs.Save(); Changed?.Invoke(); }

        public static void SetSfxEnabled(bool v) { PlayerPrefs.SetInt(K_SfxEnabled, v ? 1 : 0); Save(); }
        public static void SetMusicEnabled(bool v) { PlayerPrefs.SetInt(K_MusicEnabled, v ? 1 : 0); Save(); }
        public static void SetVibrationEnabled(bool v) { PlayerPrefs.SetInt(K_Vibration, v ? 1 : 0); Save(); }
        public static void SetSfxVolume(float v) { PlayerPrefs.SetFloat(K_SfxVolume, Mathf.Clamp01(v)); Save(); }
        public static void SetMusicVolume(float v) { PlayerPrefs.SetFloat(K_MusicVolume, Mathf.Clamp01(v)); Save(); }
        public static void SetDifficulty(int v) { PlayerPrefs.SetInt(K_Difficulty, Mathf.Clamp(v, 0, 2)); Save(); }
        public static void SetBallSkin(int v) { PlayerPrefs.SetInt(K_BallSkin, Mathf.Clamp(v, 0, 3)); Save(); }

        public static void Vibrate()
        {
            if (!VibrationEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
