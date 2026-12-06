using System.Collections.Generic;
using UnityEngine;

namespace RollingSky
{
    /// <summary>Tüm sesler: döngülü müzik + SFX havuzu. Klipler Resources/Audio altından yüklenir.</summary>
    public class RollingSkyAudio : MonoBehaviour
    {
        public static RollingSkyAudio Instance { get; private set; }

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _musicSource;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            for (int i = 0; i < 6; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _pool.Add(s);
            }

            string[] keys = { "click", "jump", "coin", "crash", "land", "victory", "gameover" };
            foreach (string k in keys)
            {
                var clip = Resources.Load<AudioClip>("Audio/" + k);
                if (clip != null) _clips[k] = clip;
            }
            var music = Resources.Load<AudioClip>("Audio/music_loop");
            if (music != null) _musicSource.clip = music;

            RollingSkySettings.Changed += ApplySettings;
            ApplySettings();
        }

        void OnDestroy()
        {
            RollingSkySettings.Changed -= ApplySettings;
        }

        public void ApplySettings()
        {
            if (_musicSource == null) return;
            _musicSource.volume = RollingSkySettings.MusicEnabled ? RollingSkySettings.MusicVolume : 0f;
            if (RollingSkySettings.MusicEnabled && _musicSource.clip != null && !_musicSource.isPlaying)
                _musicSource.Play();
            else if (!RollingSkySettings.MusicEnabled && _musicSource.isPlaying)
                _musicSource.Pause();
        }

        public void StartMusic() { ApplySettings(); }

        public void PlaySfx(string key)
        {
            if (!RollingSkySettings.SfxEnabled) return;
            if (!_clips.TryGetValue(key, out AudioClip clip) || clip == null) return;
            float vol = RollingSkySettings.SfxVolume;
            foreach (var s in _pool)
            {
                if (!s.isPlaying)
                {
                    s.volume = vol;
                    s.PlayOneShot(clip);
                    return;
                }
            }
            if (_pool.Count > 0)
            {
                _pool[0].volume = vol;
                _pool[0].PlayOneShot(clip);
            }
        }

        public void PlayClick() { PlaySfx("click"); }
        public void PlayJump() { PlaySfx("jump"); }
        public void PlayCoin() { PlaySfx("coin"); }
        public void PlayCrash() { PlaySfx("crash"); }
        public void PlayLand() { PlaySfx("land"); }
        public void PlayVictory() { PlaySfx("victory"); }
        public void PlayGameOver() { PlaySfx("gameover"); }
    }
}
