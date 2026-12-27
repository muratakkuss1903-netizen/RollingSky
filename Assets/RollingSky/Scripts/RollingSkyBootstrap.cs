using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace RollingSky
{
    /// <summary>
    /// Ana akış denetçisi: dünya kurulumu (kamera/ışık/gök), durum makinesi,
    /// pause, çarpışma/zafer akışları. Godot sürümündeki main.gd karşılığıdır.
    /// </summary>
    public class RollingSkyBootstrap : MonoBehaviour
    {
        enum State { Splash, Menu, Playing, Crashed, Finished, GameOver }

        static readonly Color[] SkyTops = { new Color(0.05f, 0.12f, 0.45f), new Color(0.20f, 0.10f, 0.45f), new Color(0.03f, 0.03f, 0.16f), new Color(0.05f, 0.35f, 0.45f), new Color(0.30f, 0.16f, 0.05f) };
        static readonly Color[] SkyHorizons = { new Color(0.28f, 0.45f, 0.78f), new Color(1f, 0.45f, 0.55f), new Color(0.25f, 0.20f, 0.65f), new Color(0.45f, 1f, 0.85f), new Color(1f, 0.70f, 0.30f) };
        static readonly Color[] SkyGrounds = { new Color(0.04f, 0.05f, 0.14f), new Color(0.16f, 0.06f, 0.18f), new Color(0.02f, 0.02f, 0.08f), new Color(0.03f, 0.14f, 0.16f), new Color(0.18f, 0.10f, 0.04f) };
        static readonly Color[] SunColors = { new Color(1f, 0.95f, 0.85f), new Color(1f, 0.65f, 0.45f), new Color(0.65f, 0.75f, 1f), new Color(0.85f, 1f, 0.92f), new Color(1f, 0.80f, 0.50f) };
        static readonly Color[] FogColors = { new Color(0.30f, 0.45f, 0.72f), new Color(0.95f, 0.5f, 0.6f), new Color(0.25f, 0.25f, 0.6f), new Color(0.45f, 0.95f, 0.85f), new Color(0.95f, 0.70f, 0.38f) };

        State _state = State.Splash;
        bool _paused;
        bool _runVictory;
        bool _submitted;
        float _prevDistance;

        PlayerBall _player;
        TrackGenerator _track;
        CameraFollow _cameraFollow;
        MenuUI _ui;
        Light _sun;
        Material _skyMat;

        Color _targetTop, _targetHorizon, _targetGround, _targetSun, _targetFog;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            QualitySettings.antiAliasing = 4;

            EnsureAudio();
            EnsureLightAndSky();
            EnsurePlayer();
            EnsureTrack();
            EnsureCamera();
            SetupPostProcessing();
            EnsureUI();
            WireEvents();
            ApplyDifficulty();
            if (_player != null) _player.SetSkin(RollingSkySettings.BallSkin);

            GameManager.ResetForRun();
            _prevDistance = 0f;
            _player.ResetToStart();
            _player.StopControl();
            _ui.ShowSplash();
            _state = State.Splash;
            StartCoroutine(SplashRoutine());
        }

        void EnsureAudio()
        {
            if (Object.FindAnyObjectByType<RollingSkyAudio>() == null)
            {
                var go = new GameObject("RollingSkyAudio");
                go.AddComponent<RollingSkyAudio>();
            }
        }

        void EnsureLightAndSky()
        {
            _sun = null;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l.type == LightType.Directional) { _sun = l; break; }
            }
            if (_sun == null)
            {
                var go = new GameObject("Sun");
                _sun = go.AddComponent<Light>();
                _sun.type = LightType.Directional;
                go.transform.rotation = Quaternion.Euler(-52f, -35f, 0f);
            }
            _sun.intensity = 1.3f;
            _sun.shadows = LightShadows.Soft;
            _sun.color = SunColors[0];

            var skyShader = Shader.Find("Skybox/Procedural");
            if (RenderSettings.skybox == null && skyShader != null)
                RenderSettings.skybox = new Material(skyShader);
            _skyMat = RenderSettings.skybox;
            SetSkyColors(SkyTops[0], SkyHorizons[0], SkyGrounds[0]);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.fogColor = FogColors[0];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;

            _targetTop = SkyTops[0];
            _targetHorizon = SkyHorizons[0];
            _targetGround = SkyGrounds[0];
            _targetSun = SunColors[0];
            _targetFog = FogColors[0];
        }

        void SetSkyColors(Color top, Color horizon, Color ground)
        {
            if (_skyMat == null) return;
            if (_skyMat.HasProperty("_SkyColor")) _skyMat.SetColor("_SkyColor", top);
            if (_skyMat.HasProperty("_SkyHorizonColor")) _skyMat.SetColor("_SkyHorizonColor", horizon);
            if (_skyMat.HasProperty("_GroundColor")) _skyMat.SetColor("_GroundColor", ground);
            // Bazı sürümlerde alternatif isimler:
            if (_skyMat.HasProperty("_SkyTintColor")) _skyMat.SetColor("_SkyTintColor", top);
        }

        void EnsurePlayer()
        {
            _player = Object.FindAnyObjectByType<PlayerBall>();
            if (_player == null)
            {
                var go = new GameObject("Player");
                go.AddComponent<Rigidbody>();
                go.AddComponent<SphereCollider>();
                _player = go.AddComponent<PlayerBall>();
            }
        }

        void EnsureTrack()
        {
            _track = Object.FindAnyObjectByType<TrackGenerator>();
            if (_track == null)
            {
                var go = new GameObject("Track");
                _track = go.AddComponent<TrackGenerator>();
            }
        }

        void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
                go.transform.position = new Vector3(0f, 4f, 6.5f);
            }
            if (cam.GetComponent<AudioListener>() == null && Object.FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
            if (cam.GetComponent<UniversalAdditionalCameraData>() == null)
                cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camData.antialiasingQuality = AntialiasingQuality.Medium;
            }

            _cameraFollow = cam.GetComponent<CameraFollow>();
            if (_cameraFollow == null) _cameraFollow = cam.gameObject.AddComponent<CameraFollow>();
            _cameraFollow.Target = _player.transform;
        }

        void SetupPostProcessing()
        {
            // Volume tipleri reflection ile çözülür (asmdef/bağımlılık farklarında derleme kırılmaz).
            if (GameObject.Find("RollingSkyVolume") != null) return;
            var volType = System.Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            var profType = System.Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            var caType = System.Type.GetType("UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
            if (volType == null || profType == null || caType == null) return;

            var go = new GameObject("RollingSkyVolume");
            var volume = go.AddComponent(volType);
            var profile = ScriptableObject.CreateInstance(profType);

            MethodInfo addMethod = null;
            foreach (var m in profType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.Name == "Add" && m.IsGenericMethod && m.GetGenericArguments().Length == 1 &&
                    m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(bool))
                {
                    addMethod = m;
                    break;
                }
            }
            if (addMethod == null) return;
            object ca = addMethod.MakeGenericMethod(caType).Invoke(profile, new object[] { true });
            SetFloatParam(ca, "postExposure", 0.15f);
            SetFloatParam(ca, "contrast", 10f);
            SetFloatParam(ca, "saturation", 18f);

            volType.GetProperty("sharedProfile")?.SetValue(volume, profile);
            volType.GetProperty("isGlobal")?.SetValue(volume, true);
        }

        static void SetFloatParam(object component, string propertyName, float value)
        {
            if (component == null) return;
            var prop = component.GetType().GetProperty(propertyName);
            if (prop == null) return;
            object param = prop.GetValue(component);
            param?.GetType().GetProperty("value")?.SetValue(param, value);
        }

        void EnsureUI()
        {
            _ui = Object.FindAnyObjectByType<MenuUI>();
            if (_ui == null)
            {
                var go = new GameObject("RollingSkyUI");
                _ui = go.AddComponent<MenuUI>();
            }
        }

        void WireEvents()
        {
            _player.Crashed += OnPlayerCrashed;
            GameManager.VictoryReached += OnVictoryReached;
            if (_track != null) _track.BiomeChanged += OnBiomeChanged;

            _ui.PlayPressed += OnPlayPressed;
            _ui.ResumePressed += () => SetPaused(false);
            _ui.RestartPressed += RestartRun;
            _ui.MenuPressed += GoToMenu;
            _ui.ContinuePressed += OnContinuePressed;
            _ui.PausePressed += TogglePause;
            _ui.MoveLeftPressed += () => _player.MoveLeft();
            _ui.MoveRightPressed += () => _player.MoveRight();
            _ui.JumpPressed += () => _player.DoJump();
            _ui.SplashSkipPressed += OnSplashSkip;
            _ui.DifficultyChanged += OnDifficultyChanged;
            _ui.BallSkinChanged += idx => { if (_player != null) _player.SetSkin(idx); };
            _ui.ExitRequested += OnExitRequested;
        }

        void OnDestroy()
        {
            if (_player != null) _player.Crashed -= OnPlayerCrashed;
            GameManager.VictoryReached -= OnVictoryReached;
            if (_track != null) _track.BiomeChanged -= OnBiomeChanged;
        }

        // ------------------------------------------------------------------ akış

        IEnumerator SplashRoutine()
        {
            yield return new WaitForSecondsRealtime(1.9f);
            if (_state == State.Splash) ShowMenuState();
        }

        void OnSplashSkip()
        {
            if (_state == State.Splash) ShowMenuState();
        }

        /// <summary>
        /// Çıkış isteği: Editörde Application.Quit() çalışmaz; bu yüzden panelden gelen istekte
        /// gerçek oyunda Application.Quit(), editörde log yazılır (kullanıcı Play'i durdurur).
        /// </summary>
        void OnExitRequested()
        {
#if UNITY_EDITOR
            Debug.LogWarning("[RollingSky] Çıkış istendi (editörde gerçek çıkış yok — Play'i durdurun).");
#else
            Application.Quit();
#endif
        }

        void ShowMenuState()
        {
            _state = State.Menu;
            Time.timeScale = 1f;
            _paused = false;
            _ui.ShowMainMenu();
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.StartMusic();
        }

        void OnPlayPressed()
        {
            RollingSkySave.SetPlayerName(_ui.PlayerNameInput);
            StartRun();
        }

        void StartRun()
        {
            ApplyDifficulty();
            _submitted = false;
            _runVictory = false;
            _paused = false;
            GameManager.ResetForRun();
            if (_track != null) _track.ResetTrack();
            _player.ResetToStart();
            _prevDistance = 0f;
            _player.BeginRun();
            _state = State.Playing;
            Time.timeScale = 1f;
            _ui.HideAllPanels();
            _ui.SetHudVisible(true);
        }

        void RestartRun()
        {
            SubmitOnce();
            StartRun();
        }

        void GoToMenu()
        {
            SubmitOnce();
            Time.timeScale = 1f;
            _paused = false;
            GameManager.ResetForRun();
            if (_track != null) _track.ResetTrack();
            _player.ResetToStart();
            _player.StopControl();
            _prevDistance = 0f;
            _state = State.Menu;
            _ui.ShowMainMenu();
        }

        bool SubmitOnce()
        {
            if (_submitted) return false;
            _submitted = true;
            return RollingSkySave.SubmitRun(GameManager.Score, GameManager.Distance, _runVictory);
        }

        void TogglePause()
        {
            if (_state != State.Playing) return;
            SetPaused(!_paused);
        }

        void SetPaused(bool value)
        {
            if (_state != State.Playing) return;
            _paused = value;
            Time.timeScale = value ? 0f : 1f;
            _ui.ShowPause(value);
        }

        void OnPlayerCrashed(string reason)
        {
            if (_state != State.Playing) return;
            _state = State.Crashed;
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayCrash();
            RollingSkySettings.Vibrate();
            if (_cameraFollow != null) _cameraFollow.AddShake(0.9f);
            StartCoroutine(CrashRoutine(reason));
        }

        IEnumerator CrashRoutine(string reason)
        {
            yield return new WaitForSecondsRealtime(1.05f);
            FinishRun(reason);
        }

        void FinishRun(string reason)
        {
            if (_state == State.GameOver) return;
            _state = State.GameOver;
            Time.timeScale = 0f;
            _paused = false;
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayGameOver();
            bool isNew = SubmitOnce();
            _ui.ShowGameOver(false, reason, isNew);
        }

        void OnVictoryReached()
        {
            if (_state != State.Playing) return;
            _state = State.Finished;
            _runVictory = true;
            _player.StopControl();
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayVictory();
            RollingSkySettings.Vibrate();
            if (_cameraFollow != null) _cameraFollow.AddShake(0.35f);
            StartCoroutine(VictoryRoutine());
        }

        IEnumerator VictoryRoutine()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            if (_state != State.Finished) yield break;
            Time.timeScale = 0f;
            bool predictedNew = GameManager.Score > RollingSkySave.HighScore;
            _ui.ShowGameOver(true, "1000 m hedefini tamamladın!", predictedNew);
        }

        void OnContinuePressed()
        {
            if (_state != State.Finished) return;
            GameManager.EndlessMode = true;
            _ui.HideAllPanels();
            _ui.SetHudVisible(true);
            _state = State.Playing;
            Time.timeScale = 1f;
            _player.ResumeEndless();
        }

        void OnDifficultyChanged(int d)
        {
            ApplyDifficulty();
        }

        void ApplyDifficulty()
        {
            int d = RollingSkySettings.Difficulty;
            GameManager.ScoreMultiplier = d == 0 ? 1f : (d == 2 ? 2f : 1.5f);
            if (_player != null) _player.SetDifficulty(d);
            if (_track != null) _track.SetDifficulty(d);
        }

        void OnBiomeChanged(int idx)
        {
            if (idx < 0 || idx >= SkyTops.Length) return;
            _targetTop = SkyTops[idx];
            _targetHorizon = SkyHorizons[idx];
            _targetGround = SkyGrounds[idx];
            _targetSun = SunColors[idx];
            _targetFog = FogColors[idx];
        }

        // ------------------------------------------------------------------ döngü

        void FixedUpdate()
        {
            if (_state != State.Playing || _paused) return;
            float dist = _player.DistanceTravelled;
            float delta = dist - _prevDistance;
            _prevDistance = dist;
            if (delta > 0f) GameManager.AddDistance(delta);
            GameManager.Speed = _player.CurrentSpeed;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                {
                    if (_state == State.Playing) TogglePause();
                }
                if (kb.rKey.wasPressedThisFrame)
                {
                    if (_state == State.Playing || _state == State.Finished || _state == State.GameOver)
                        RestartRun();
                }
            }

            // Biyom renklerine yumuşak geçiş
            float w = 1f - Mathf.Exp(-0.8f * Time.deltaTime);
            if (_sun != null) _sun.color = Color.Lerp(_sun.color, _targetSun, w);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _targetFog, w);
            if (_skyMat != null && _skyMat.HasProperty("_SkyColor"))
            {
                var top = Color.Lerp(_skyMat.GetColor("_SkyColor"), _targetTop, w);
                var horizon = _skyMat.HasProperty("_SkyHorizonColor")
                    ? Color.Lerp(_skyMat.GetColor("_SkyHorizonColor"), _targetHorizon, w) : _targetHorizon;
                var ground = _skyMat.HasProperty("_GroundColor")
                    ? Color.Lerp(_skyMat.GetColor("_GroundColor"), _targetGround, w) : _targetGround;
                if (_skyMat.HasProperty("_SkyHorizonColor")) _skyMat.SetColor("_SkyHorizonColor", horizon);
                if (_skyMat.HasProperty("_GroundColor")) _skyMat.SetColor("_GroundColor", ground);
                _skyMat.SetColor("_SkyColor", top);
            }
        }
    }
}
