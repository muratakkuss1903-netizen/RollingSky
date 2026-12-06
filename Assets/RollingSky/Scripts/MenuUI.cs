using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RollingSky
{
    /// <summary>
    /// Tüm UI: Splash, Ana Menü, Ayarlar, Pause, Game Over/Victory ve HUD.
    /// Godot sürümündeki .tscn menülerin kodla kurulan karşılığıdır.
    /// </summary>
    public class MenuUI : MonoBehaviour
    {
        public event Action PlayPressed;
        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action MenuPressed;
        public event Action ContinuePressed;
        public event Action PausePressed;
        public event Action MoveLeftPressed;
        public event Action MoveRightPressed;
        public event Action JumpPressed;
        public event Action SplashSkipPressed;
        public event Action<int> DifficultyChanged;

        GameObject _splashPanel;
        GameObject _mainMenuPanel;
        GameObject _pausePanel;
        GameObject _gameOverPanel;
        GameObject _settingsPanel;
        GameObject _hudRoot;

        Image _splashFill;
        float _splashStartTime;

        Text _scoreLabel;
        Text _distanceLabel;
        Text _coinLabel;
        Text _hudRecordLabel;
        Text _progressLabel;
        Image _progressFill;
        Text _feedbackLabel;
        Coroutine _feedbackRoutine;
        int _lastCoins;

        InputField _nameField;
        Text _mainRecordLabel;

        Toggle _sfxToggle;
        Toggle _musicToggle;
        Toggle _vibrationToggle;
        Slider _sfxSlider;
        Slider _musicSlider;

        Text _gameOverTitle;
        Text _gameOverReason;
        Text _gameOverScore;
        Text _gameOverDetail;
        Text _gameOverRecord;
        GameObject _continueButtonGo;

        readonly Button[] _difficultyButtons = new Button[3];
        static readonly Color[] DiffColors =
        {
            new Color(0.2f, 1f, 0.75f),
            new Color(0f, 0.9f, 1f),
            new Color(1f, 0f, 0.55f),
        };

        bool _built;

        void Awake()
        {
            if (!_built)
            {
                BuildAll();
                _built = true;
            }
        }

        void OnDestroy()
        {
            GameManager.ScoreChanged -= OnScoreChanged;
            GameManager.CoinsChanged -= OnCoinsChanged;
            GameManager.DistanceChanged -= OnDistanceChanged;
            RollingSkySave.RecordsChanged -= RefreshRecords;
        }

        // ------------------------------------------------------------------ kurulum

        void BuildAll()
        {
            EnsureEventSystem();
            var canvasGo = new GameObject("RollingSkyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1152f, 648f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            BuildSplash(root);
            BuildHud(root);
            BuildMainMenu(root);
            BuildPause(root);
            BuildGameOver(root);
            BuildSettings(root);

            GameManager.ScoreChanged += OnScoreChanged;
            GameManager.CoinsChanged += OnCoinsChanged;
            GameManager.DistanceChanged += OnDistanceChanged;
            RollingSkySave.RecordsChanged += RefreshRecords;

            _splashPanel.SetActive(false);
            _mainMenuPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _hudRoot.SetActive(false);
            RefreshRecords();
            OnScoreChanged(GameManager.Score);
            OnCoinsChanged(GameManager.Coins);
            OnDistanceChanged(GameManager.Distance);
        }

        static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // Doğrudan tip referansı: IL2CPP stripping'de reflection ile bulunan tip silinirdi.
            go.AddComponent<InputSystemUIInputModule>();
            DontDestroyOnLoad(go);
        }

        void PlayClick()
        {
            if (RollingSkyAudio.Instance != null) RollingSkyAudio.Instance.PlayClick();
        }

        // ------------------------------------------------------------------ paneller

        GameObject MakeFullPanel(Transform parent, string name, Color color)
        {
            var go = UiFactory.CreateGO(name, parent);
            var img = go.AddComponent<Image>();
            img.color = color;
            UiFactory.SetFull(UiFactory.Rect(go));
            return go;
        }

        GameObject MakeCard(Transform parent, float width, float height, Color color)
        {
            var go = UiFactory.CreateGO("Card", parent);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = UiFactory.Rect(go);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            return go;
        }

        void BuildSplash(Transform root)
        {
            _splashPanel = MakeFullPanel(root, "SplashPanel", new Color(0.04f, 0.05f, 0.13f, 1f));
            var bgImg = _splashPanel.GetComponent<Image>();
            var btn = _splashPanel.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(() =>
            {
                PlayClick();
                SplashSkipPressed?.Invoke();
            });

            var card = MakeCard(_splashPanel.transform, 760f, 340f, UiFactory.ColPanel);
            float y = 28f;
            var title = UiFactory.CreateText(card.transform, "Logo", "ROLLING SKY", 64, UiFactory.ColCyan);
            y = UiFactory.PlaceStretch(UiFactory.Rect(title.gameObject), y, 84f, 8f) + 10f;
            var sub = UiFactory.CreateText(card.transform, "Subtitle", "3D Top Koşusu", 26, UiFactory.ColYellow);
            y = UiFactory.PlaceStretch(UiFactory.Rect(sub.gameObject), y, 36f, 8f) + 22f;
            var barBg = UiFactory.CreateProgressBar(card.transform, "LoadingBar", UiFactory.ColCyan);
            y = UiFactory.PlaceCenter(UiFactory.Rect(barBg.transform.parent.gameObject), y, 24f, 400f) + 18f;
            _splashFill = barBg;
            var hint = UiFactory.CreateText(card.transform, "Hint", "Devam etmek için tıklayın", 16, UiFactory.ColMuted);
            UiFactory.PlaceStretch(UiFactory.Rect(hint.gameObject), y, 24f, 8f);
        }

        void BuildHud(Transform root)
        {
            _hudRoot = UiFactory.CreateGO("HUD", root);
            UiFactory.SetFull(UiFactory.Rect(_hudRoot));

            // Üst bar (yatay)
            var topBar = UiFactory.CreateGO("TopBar", _hudRoot.transform);
            var topRt = UiFactory.Rect(topBar);
            UiFactory.SetRect(topRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -48f), new Vector2(-16f, -12f));
            var hlg = topBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            _scoreLabel = MakeHudLabel(topBar.transform, "SKOR  0", 28, UiFactory.ColYellow, TextAnchor.MiddleLeft, 230f);
            _distanceLabel = MakeHudLabel(topBar.transform, "0 m", 22, UiFactory.ColText, TextAnchor.MiddleLeft, 150f);
            var spacer = UiFactory.CreateGO("Spacer", topBar.transform);
            var sle = spacer.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            _hudRecordLabel = MakeHudLabel(topBar.transform, "EN İYİ: 0", 15, UiFactory.ColMuted, TextAnchor.MiddleRight, 250f);
            _coinLabel = MakeHudLabel(topBar.transform, "ELMAS  0", 24, UiFactory.ColCyan, TextAnchor.MiddleRight, 170f);

            // İlerleme çubuğu
            var fill = UiFactory.CreateProgressBar(_hudRoot.transform, "VictoryProgress", UiFactory.ColCyan);
            UiFactory.SetRect(UiFactory.Rect(fill.transform.parent.gameObject),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -66f), new Vector2(-16f, -52f));
            _progressFill = fill;
            _progressLabel = UiFactory.CreateText(_hudRoot.transform, "ProgressLabel", "ZAFER: 0 / 1000 m", 15, UiFactory.ColText, TextAnchor.MiddleLeft);
            UiFactory.SetRect(UiFactory.Rect(_progressLabel.gameObject),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -92f), new Vector2(-16f, -68f));

            // Pause düğmesi
            var pauseBtn = UiFactory.CreateButton(_hudRoot.transform, "PauseButton", "II",
                new Color(0.05f, 0.1f, 0.24f, 0.85f), () => { PlayClick(); PausePressed?.Invoke(); }, 22);
            var pauseLabel = pauseBtn.transform.Find("Text").GetComponent<Text>();
            pauseLabel.color = UiFactory.ColCyan;
            UiFactory.SetRect(UiFactory.Rect(pauseBtn.gameObject),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -154f), new Vector2(-16f, -98f));

            // Geri bildirim yazısı (+50 ELMAS!)
            _feedbackLabel = UiFactory.CreateText(_hudRoot.transform, "Feedback", "+50 ELMAS!", 36, UiFactory.ColCyan);
            var fbRt = UiFactory.Rect(_feedbackLabel.gameObject);
            fbRt.anchorMin = new Vector2(0.5f, 0.5f);
            fbRt.anchorMax = new Vector2(0.5f, 0.5f);
            fbRt.pivot = new Vector2(0.5f, 0.5f);
            fbRt.offsetMin = new Vector2(-220f, 120f);
            fbRt.offsetMax = new Vector2(220f, 170f);
            _feedbackLabel.color = new Color(_feedbackLabel.color.r, _feedbackLabel.color.g, _feedbackLabel.color.b, 0f);

            // Dokunmatik düğmeler
            MakeTouchButton(_hudRoot.transform, "<", new Vector2(18f, -98f), new Vector2(98f, -18f),
                new Vector2(0f, 0f), () => MoveLeftPressed?.Invoke());
            MakeTouchButton(_hudRoot.transform, ">", new Vector2(112f, -98f), new Vector2(192f, -18f),
                new Vector2(0f, 0f), () => MoveRightPressed?.Invoke());
            MakeTouchButton(_hudRoot.transform, "^", new Vector2(-98f, -98f), new Vector2(-18f, -18f),
                new Vector2(1f, 0f), () => JumpPressed?.Invoke());
        }

        Text MakeHudLabel(Transform parent, string text, int size, Color color, TextAnchor alignment, float width)
        {
            var t = UiFactory.CreateText(parent, "Label_" + text, text, size, color, alignment);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = 36f;
            UiFactory.Rect(t.gameObject).sizeDelta = new Vector2(width, 36f);
            return t;
        }

        void MakeTouchButton(Transform parent, string symbol, Vector2 offMin, Vector2 offMax, Vector2 anchor, Action onPress)
        {
            var btn = UiFactory.CreateButton(parent, "Touch_" + symbol, symbol,
                new Color(0.05f, 0.1f, 0.24f, 0.6f), () => onPress(), 34);
            var label = btn.transform.Find("Text").GetComponent<Text>();
            label.color = new Color(0.85f, 0.98f, 1f, 0.95f);
            btn.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(0.8f, 0.9f, 1f),
                pressedColor = new Color(1f, 0.4f, 1f),
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f,
            };
            UiFactory.SetRect(UiFactory.Rect(btn.gameObject), anchor, anchor, offMin, offMax);
        }

        void BuildMainMenu(Transform root)
        {
            _mainMenuPanel = MakeFullPanel(root, "MainMenuPanel", new Color(0.05f, 0.07f, 0.17f, 1f));
            var card = MakeCard(_mainMenuPanel.transform, 680f, 620f, UiFactory.ColPanel);
            float y = 24f;
            var title = UiFactory.CreateText(card.transform, "Logo", "ROLLING SKY", 56, UiFactory.ColCyan);
            y = UiFactory.PlaceStretch(UiFactory.Rect(title.gameObject), y, 72f, 8f) + 6f;
            var sub = UiFactory.CreateText(card.transform, "Subtitle", "Engellerden kaç, elmasları topla, 1000 m'de ZAFER'e ulaş!", 19, UiFactory.ColMagenta);
            y = UiFactory.PlaceStretch(UiFactory.Rect(sub.gameObject), y, 28f, 8f) + 8f;
            _mainRecordLabel = UiFactory.CreateText(card.transform, "Record", "EN İYİ SKOR: 0", 17, UiFactory.ColYellow);
            y = UiFactory.PlaceStretch(UiFactory.Rect(_mainRecordLabel.gameObject), y, 26f, 8f) + 10f;
            var nameLabel = UiFactory.CreateText(card.transform, "NameLabel", "Oyuncu Adı", 16, UiFactory.ColMuted);
            y = UiFactory.PlaceStretch(UiFactory.Rect(nameLabel.gameObject), y, 22f, 8f) + 4f;
            _nameField = UiFactory.CreateInputField(card.transform, "Adını yaz", RollingSkySave.PlayerName);
            y = UiFactory.PlaceCenter(UiFactory.Rect(_nameField.gameObject), y, 44f, 320f) + 14f;
            _nameField.onEndEdit.AddListener(v => { if (!string.IsNullOrWhiteSpace(v)) { PlayClick(); PlayPressed?.Invoke(); } });

            var diffLabel = UiFactory.CreateText(card.transform, "DifficultyLabel", "Zorluk", 16, UiFactory.ColMuted);
            y = UiFactory.PlaceStretch(UiFactory.Rect(diffLabel.gameObject), y, 22f, 8f) + 4f;
            var diffRow = UiFactory.CreateGO("DifficultyRow", card.transform);
            y = UiFactory.PlaceStretch(UiFactory.Rect(diffRow), y, 54f, 24f) + 14f;
            var diffHlg = diffRow.AddComponent<HorizontalLayoutGroup>();
            diffHlg.spacing = 12f;
            diffHlg.childAlignment = TextAnchor.MiddleCenter;
            diffHlg.childControlWidth = true;
            diffHlg.childControlHeight = true;
            string[] diffNames = { "KOLAY", "NORMAL", "ZOR" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = UiFactory.CreateButton(diffRow.transform, "Diff" + idx, diffNames[idx], DiffColors[idx],
                    () => { PlayClick(); SetDifficulty(idx); }, 19);
                var le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 150f;
                le.preferredHeight = 54f;
                _difficultyButtons[idx] = b;
            }
            RefreshDifficultyButtons();

            var playBtn = UiFactory.CreateButton(card.transform, "PlayButton", "OYNA", UiFactory.ColCyan, () => { PlayClick(); PlayPressed?.Invoke(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(playBtn.gameObject), y, 54f, 300f) + 12f;
            var settingsBtn = UiFactory.CreateButton(card.transform, "SettingsButton", "Ayarlar", UiFactory.ColMagenta, () => { PlayClick(); OpenSettings(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(settingsBtn.gameObject), y, 54f, 300f) + 12f;
            var quitBtn = UiFactory.CreateButton(card.transform, "QuitButton", "Çıkış", UiFactory.ColYellow, () => { PlayClick(); Application.Quit(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(quitBtn.gameObject), y, 54f, 300f) + 14f;

            var help = UiFactory.CreateText(card.transform, "Help", "A/D: şerit • SPACE/W: zıpla • ESC: duraklat • Sürükle", 14, UiFactory.ColMuted);
            y = UiFactory.PlaceStretch(UiFactory.Rect(help.gameObject), y, 22f, 8f) + 2f;
            var ver = UiFactory.CreateText(card.transform, "Version", "Unity 6 (URP) • Rolling Sky", 12, new Color(0.45f, 0.5f, 0.68f));
            UiFactory.PlaceStretch(UiFactory.Rect(ver.gameObject), y, 18f, 8f);
        }

        void BuildPause(Transform root)
        {
            _pausePanel = MakeFullPanel(root, "PausePanel", UiFactory.ColDim);
            var card = MakeCard(_pausePanel.transform, 480f, 430f, UiFactory.ColPanel);
            float y = 24f;
            var title = UiFactory.CreateText(card.transform, "Title", "DURAKLATILDI", 38, UiFactory.ColCyan);
            y = UiFactory.PlaceStretch(UiFactory.Rect(title.gameObject), y, 52f, 8f) + 14f;

            var resume = UiFactory.CreateButton(card.transform, "ResumeButton", "Devam Et", UiFactory.ColCyan, () => { PlayClick(); ResumePressed?.Invoke(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(resume.gameObject), y, 54f, 300f) + 12f;
            var restart = UiFactory.CreateButton(card.transform, "RestartButton", "Baştan Başla", UiFactory.ColYellow, () => { PlayClick(); RestartPressed?.Invoke(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(restart.gameObject), y, 54f, 300f) + 12f;
            var settings = UiFactory.CreateButton(card.transform, "SettingsButton", "Ayarlar", UiFactory.ColMagenta, () => { PlayClick(); OpenSettings(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(settings.gameObject), y, 54f, 300f) + 12f;
            var menu = UiFactory.CreateButton(card.transform, "MenuButton", "Ana Menü", UiFactory.ColCyan, () => { PlayClick(); MenuPressed?.Invoke(); });
            UiFactory.PlaceCenter(UiFactory.Rect(menu.gameObject), y, 54f, 300f);
        }

        void BuildGameOver(Transform root)
        {
            _gameOverPanel = MakeFullPanel(root, "GameOverPanel", new Color(0.02f, 0.03f, 0.08f, 0.85f));
            var card = MakeCard(_gameOverPanel.transform, 580f, 500f, UiFactory.ColPanel);
            float y = 26f;
            _gameOverTitle = UiFactory.CreateText(card.transform, "Title", "OYUN BİTTİ", 46, new Color(1f, 0.45f, 0.45f));
            y = UiFactory.PlaceStretch(UiFactory.Rect(_gameOverTitle.gameObject), y, 60f, 8f) + 8f;
            _gameOverReason = UiFactory.CreateText(card.transform, "Reason", "Engele çarptın!", 19, new Color(0.85f, 0.88f, 1f));
            y = UiFactory.PlaceStretch(UiFactory.Rect(_gameOverReason.gameObject), y, 28f, 8f) + 12f;
            _gameOverScore = UiFactory.CreateText(card.transform, "Score", "SKOR: 0", 32, UiFactory.ColYellow);
            y = UiFactory.PlaceStretch(UiFactory.Rect(_gameOverScore.gameObject), y, 44f, 8f) + 8f;
            _gameOverDetail = UiFactory.CreateText(card.transform, "Detail", "Mesafe: 0 m", 17, UiFactory.ColMuted);
            y = UiFactory.PlaceStretch(UiFactory.Rect(_gameOverDetail.gameObject), y, 26f, 8f) + 8f;
            _gameOverRecord = UiFactory.CreateText(card.transform, "Record", "En iyi skor: 0", 18, new Color(0f, 1f, 0.65f));
            y = UiFactory.PlaceStretch(UiFactory.Rect(_gameOverRecord.gameObject), y, 26f, 8f) + 16f;

            var replay = UiFactory.CreateButton(card.transform, "ReplayButton", "Tekrar Oyna", UiFactory.ColCyan, () => { PlayClick(); RestartPressed?.Invoke(); });
            y = UiFactory.PlaceCenter(UiFactory.Rect(replay.gameObject), y, 54f, 320f) + 12f;
            var cont = UiFactory.CreateButton(card.transform, "ContinueButton", "Sonsuz Modda Devam Et", UiFactory.ColMagenta, () => { PlayClick(); ContinuePressed?.Invoke(); });
            _continueButtonGo = cont.gameObject;
            y = UiFactory.PlaceCenter(UiFactory.Rect(cont.gameObject), y, 54f, 320f) + 12f;
            var menu = UiFactory.CreateButton(card.transform, "MenuButton", "Ana Menü", UiFactory.ColYellow, () => { PlayClick(); MenuPressed?.Invoke(); });
            UiFactory.PlaceCenter(UiFactory.Rect(menu.gameObject), y, 54f, 320f);
        }

        void BuildSettings(Transform root)
        {
            _settingsPanel = MakeFullPanel(root, "SettingsPanel", new Color(0.02f, 0.03f, 0.08f, 0.72f));
            var card = MakeCard(_settingsPanel.transform, 540f, 450f, UiFactory.ColPanel);
            float y = 22f;
            var title = UiFactory.CreateText(card.transform, "Title", "AYARLAR", 34, UiFactory.ColCyan);
            y = UiFactory.PlaceStretch(UiFactory.Rect(title.gameObject), y, 46f, 8f) + 14f;

            var sfxRow = UiFactory.CreateToggleRow(card.transform, "Ses Efektleri", RollingSkySettings.SfxEnabled,
                v => RollingSkySettings.SetSfxEnabled(v), out _sfxToggle);
            y = UiFactory.PlaceStretch(UiFactory.Rect(sfxRow), y, 40f, 28f) + 8f;

            var musicRow = UiFactory.CreateToggleRow(card.transform, "Müzik", RollingSkySettings.MusicEnabled,
                v => RollingSkySettings.SetMusicEnabled(v), out _musicToggle);
            y = UiFactory.PlaceStretch(UiFactory.Rect(musicRow), y, 40f, 28f) + 8f;

            var vibRow = UiFactory.CreateToggleRow(card.transform, "Titreşim", RollingSkySettings.VibrationEnabled,
                v =>
                {
                    RollingSkySettings.SetVibrationEnabled(v);
                    if (v) RollingSkySettings.Vibrate();
                }, out _vibrationToggle);
            y = UiFactory.PlaceStretch(UiFactory.Rect(vibRow), y, 40f, 28f) + 14f;

            var sfxSliderRow = UiFactory.CreateSliderRow(card.transform, "SFX Seviyesi", RollingSkySettings.SfxVolume,
                v => RollingSkySettings.SetSfxVolume(v), out _sfxSlider);
            y = UiFactory.PlaceStretch(UiFactory.Rect(sfxSliderRow), y, 40f, 28f) + 8f;

            var musicSliderRow = UiFactory.CreateSliderRow(card.transform, "Müzik Seviyesi", RollingSkySettings.MusicVolume,
                v => RollingSkySettings.SetMusicVolume(v), out _musicSlider);
            y = UiFactory.PlaceStretch(UiFactory.Rect(musicSliderRow), y, 40f, 28f) + 18f;

            var close = UiFactory.CreateButton(card.transform, "CloseButton", "Kapat", UiFactory.ColMagenta,
                () => { PlayClick(); _settingsPanel.SetActive(false); });
            UiFactory.PlaceCenter(UiFactory.Rect(close.gameObject), y, 54f, 300f);
        }

        // ------------------------------------------------------------------ görünürlük

        public void HideAllPanels()
        {
            HidePanels();
        }

        void HidePanels()
        {
            _splashPanel.SetActive(false);
            _mainMenuPanel.SetActive(false);
            _pausePanel.SetActive(false);
            _gameOverPanel.SetActive(false);
            _settingsPanel.SetActive(false);
        }

        public void ShowSplash()
        {
            HidePanels();
            _hudRoot.SetActive(false);
            _splashPanel.SetActive(true);
            _splashStartTime = Time.unscaledTime;
            if (_splashFill != null) _splashFill.fillAmount = 0f;
        }

        public void ShowMainMenu()
        {
            HidePanels();
            _hudRoot.SetActive(false);
            _mainMenuPanel.SetActive(true);
            if (_nameField != null) _nameField.text = RollingSkySave.PlayerName;
            RefreshRecords();
            RefreshDifficultyButtons();
        }

        public void ShowPause(bool show)
        {
            _pausePanel.SetActive(show);
            if (show) _settingsPanel.SetActive(false);
        }

        public void OpenSettings()
        {
            RefreshSettings();
            _settingsPanel.SetActive(true);
        }

        public void ShowGameOver(bool isVictory, string reason, bool isNewRecord)
        {
            HidePanels();
            _gameOverTitle.text = isVictory ? "ZAFER!" : "OYUN BİTTİ";
            _gameOverTitle.color = isVictory ? UiFactory.ColYellow : new Color(1f, 0.45f, 0.45f);
            _gameOverReason.text = reason;
            _gameOverScore.text = "SKOR:  " + GameManager.Score;
            _gameOverDetail.text = string.Format("Mesafe: {0} m   •   Elmas: {1}   •   Oyuncu: {2}",
                (int)GameManager.Distance, GameManager.Coins, RollingSkySave.PlayerName);
            _gameOverRecord.text = isNewRecord ? "YENİ YÜKSEK SKOR!" : "En iyi skor: " + RollingSkySave.HighScore;
            _continueButtonGo.SetActive(isVictory);
            _gameOverPanel.SetActive(true);
        }

        public void SetHudVisible(bool visible)
        {
            _hudRoot.SetActive(visible);
        }

        public string PlayerNameInput
        {
            get { return _nameField != null ? _nameField.text : ""; }
        }

        void SetDifficulty(int d)
        {
            RollingSkySettings.SetDifficulty(d);
            RefreshDifficultyButtons();
            DifficultyChanged?.Invoke(d);
        }

        void RefreshDifficultyButtons()
        {
            int cur = RollingSkySettings.Difficulty;
            for (int i = 0; i < _difficultyButtons.Length; i++)
            {
                var b = _difficultyButtons[i];
                if (b == null) continue;
                bool selected = i == cur;
                var img = b.targetGraphic as Image;
                if (img != null) img.color = selected ? DiffColors[i] : new Color(0.09f, 0.11f, 0.22f, 0.95f);
                var lbl = b.transform.Find("Text") != null ? b.transform.Find("Text").GetComponent<Text>() : null;
                if (lbl != null) lbl.color = selected ? UiFactory.ColDarkText : UiFactory.ColCyan;
            }
        }

        void RefreshSettings()
        {
            if (_sfxToggle != null)
            {
                _sfxToggle.SetIsOnWithoutNotify(RollingSkySettings.SfxEnabled);
                UiFactory.SetToggleVisual(_sfxToggle, RollingSkySettings.SfxEnabled);
            }
            if (_musicToggle != null)
            {
                _musicToggle.SetIsOnWithoutNotify(RollingSkySettings.MusicEnabled);
                UiFactory.SetToggleVisual(_musicToggle, RollingSkySettings.MusicEnabled);
            }
            if (_vibrationToggle != null)
            {
                _vibrationToggle.SetIsOnWithoutNotify(RollingSkySettings.VibrationEnabled);
                UiFactory.SetToggleVisual(_vibrationToggle, RollingSkySettings.VibrationEnabled);
            }
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(RollingSkySettings.SfxVolume);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(RollingSkySettings.MusicVolume);
        }

        // ------------------------------------------------------------------ HUD güncellemeleri

        void RefreshRecords()
        {
            if (_mainRecordLabel != null)
            {
                _mainRecordLabel.text = string.Format("EN İYİ SKOR: {0}   •   EN UZAK MESAFE: {1} m   •   ZAFER: {2}",
                    RollingSkySave.HighScore, (int)RollingSkySave.BestDistance, RollingSkySave.Victories);
            }
            if (_hudRecordLabel != null)
                _hudRecordLabel.text = string.Format("{0}   |   EN İYİ: {1}", RollingSkySave.PlayerName, RollingSkySave.HighScore);
        }

        void OnScoreChanged(int v)
        {
            if (_scoreLabel != null) _scoreLabel.text = "SKOR  " + v;
        }

        void OnCoinsChanged(int v)
        {
            if (_coinLabel != null) _coinLabel.text = "ELMAS  " + v;
            if (v > _lastCoins && _lastCoins >= 0 && GameManager.IsRunning && _hudRoot.activeSelf)
                ShowFeedback("+50  ELMAS!");
            _lastCoins = v;
        }

        void OnDistanceChanged(float v)
        {
            if (_distanceLabel != null) _distanceLabel.text = ((int)v) + " m";
            if (_progressFill != null)
                _progressFill.fillAmount = GameManager.EndlessMode ? 1f : Mathf.Clamp01(v / GameManager.VictoryDistance);
            if (_progressLabel != null)
            {
                _progressLabel.text = GameManager.EndlessMode
                    ? "SONSUZ MOD"
                    : string.Format("ZAFER: {0} / {1} m", (int)v, (int)GameManager.VictoryDistance);
            }
        }

        public void ShowFeedback(string text)
        {
            if (_feedbackRoutine != null) StopCoroutine(_feedbackRoutine);
            _feedbackRoutine = StartCoroutine(FeedbackRoutine(text));
        }

        IEnumerator FeedbackRoutine(string text)
        {
            _feedbackLabel.text = text;
            var c = _feedbackLabel.color;
            _feedbackLabel.color = new Color(c.r, c.g, c.b, 1f);
            _feedbackLabel.rectTransform.localScale = Vector3.one * 1.25f;
            float t = 0f;
            while (t < 0.85f)
            {
                t += Time.unscaledDeltaTime;
                float elapsed = t;
                float scale = elapsed < 0.18f ? Mathf.Lerp(1.25f, 1f, elapsed / 0.18f) : 1f;
                _feedbackLabel.rectTransform.localScale = Vector3.one * scale;
                float alpha = elapsed < 0.4f ? 1f : Mathf.Clamp01(1f - (elapsed - 0.4f) / 0.45f);
                _feedbackLabel.color = new Color(c.r, c.g, c.b, alpha);
                yield return null;
            }
            _feedbackLabel.color = new Color(c.r, c.g, c.b, 0f);
            _feedbackRoutine = null;
        }

        void Update()
        {
            if (_splashPanel != null && _splashPanel.activeSelf && _splashFill != null)
            {
                _splashFill.fillAmount = Mathf.Clamp01((Time.unscaledTime - _splashStartTime) / 1.8f);
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    PlayClick();
                    SplashSkipPressed?.Invoke();
                }
            }
        }
    }
}
