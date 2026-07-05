using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SigiriyaRun.Core;
using SigiriyaRun.Audio;
using SigiriyaRun.Player;

namespace SigiriyaRun.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Start UI & Difficulty Selector")]
        [SerializeField] private Text startHighScoreText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Text difficultyDescriptionText;

        [Header("HUD UI")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text distanceText;
        [SerializeField] private Text coinsText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text hudDifficultyBadgeText;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonText;
        [SerializeField] private Button pauseButton;

        [Header("On-Screen Controls")]
        [SerializeField] private InputHandler inputHandler;
        [SerializeField] private GameObject touchControlsRoot;
        [SerializeField] private Button btnLeft;
        [SerializeField] private Button btnRight;
        [SerializeField] private Button btnJump;
        [SerializeField] private Button btnSlide;

        [Header("Pause UI & Live Audio")]
        [SerializeField] private Slider pauseBgmSlider;
        [SerializeField] private Text pauseBgmValueText;
        [SerializeField] private Slider pauseSfxSlider;
        [SerializeField] private Text pauseSfxValueText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;

        [Header("Settings Panel")]
        [SerializeField] private Slider settingsBgmSlider;
        [SerializeField] private Text settingsBgmValueText;
        [SerializeField] private Slider settingsSfxSlider;
        [SerializeField] private Text settingsSfxValueText;
        [SerializeField] private Slider settingsSensitivitySlider;
        [SerializeField] private Text settingsSensitivityValueText;
        [SerializeField] private Button touchControlsToggleButton;
        [SerializeField] private Text touchControlsToggleText;
        [SerializeField] private Button closeSettingsButton;

        [Header("Game Over UI")]
        [SerializeField] private Text finalScoreText;
        [SerializeField] private Text finalCoinsText;
        [SerializeField] private Text bestScoreText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Button restartButton;

        private bool _subscribedGame;
        private bool _subscribedAudio;
        private bool _subscribedInput;
        private bool _updatingSliders;

        private static readonly Color EasyActiveCol = new Color(0.18f, 0.62f, 0.28f);
        private static readonly Color NormalActiveCol = new Color(0.84f, 0.52f, 0.12f);
        private static readonly Color HardActiveCol = new Color(0.78f, 0.18f, 0.16f);
        private static readonly Color InactiveDiffCol = new Color(0.24f, 0.18f, 0.13f, 0.85f);

        private void Awake()
        {
            BindButtonsAndSliders();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshAll();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            TrySubscribe();
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && speedText != null)
            {
                speedText.text = $"{GameManager.Instance.CurrentRunSpeed:0.0} m/s";
            }
        }

        private void BindButtonsAndSliders()
        {
            if (startButton != null)
                startButton.onClick.AddListener(() => GameManager.Instance?.StartGame());
            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());
            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => GameManager.Instance?.ResumeGame());
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());
            if (restartButton != null)
                restartButton.onClick.AddListener(() => GameManager.Instance?.RestartGame());

            // Difficulty buttons
            if (easyButton != null)
                easyButton.onClick.AddListener(() => GameManager.Instance?.SetDifficulty(DifficultyLevel.Easy));
            if (normalButton != null)
                normalButton.onClick.AddListener(() => GameManager.Instance?.SetDifficulty(DifficultyLevel.Normal));
            if (hardButton != null)
                hardButton.onClick.AddListener(() => GameManager.Instance?.SetDifficulty(DifficultyLevel.Hard));

            // Settings open/close
            if (openSettingsButton != null)
                openSettingsButton.onClick.AddListener(OpenSettings);
            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(CloseSettings);

            // Mute toggle
            if (muteButton != null)
                muteButton.onClick.AddListener(() => AudioManager.Instance?.ToggleMute());

            // Audio sliders (both Settings and Pause stay perfectly synced)
            if (settingsBgmSlider != null)
                settingsBgmSlider.onValueChanged.AddListener(OnBgmSliderChanged);
            if (pauseBgmSlider != null)
                pauseBgmSlider.onValueChanged.AddListener(OnBgmSliderChanged);
            if (settingsSfxSlider != null)
                settingsSfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            if (pauseSfxSlider != null)
                pauseSfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);

            // Controls settings
            if (settingsSensitivitySlider != null)
                settingsSensitivitySlider.onValueChanged.AddListener(OnSensitivitySliderChanged);
            if (touchControlsToggleButton != null)
                touchControlsToggleButton.onClick.AddListener(() => inputHandler?.ToggleOnScreenControls());

            // Instant zero-latency PointerDown triggers for on-screen control buttons
            BindInstantTouchButton(btnLeft, () => inputHandler?.TriggerLeft());
            BindInstantTouchButton(btnRight, () => inputHandler?.TriggerRight());
            BindInstantTouchButton(btnJump, () => inputHandler?.TriggerJump());
            BindInstantTouchButton(btnSlide, () => inputHandler?.TriggerSlide());
        }

        private static void BindInstantTouchButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            EventTrigger trigger = button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entry.callback.AddListener(_ => action?.Invoke());
            trigger.triggers.Add(entry);
        }

        private void OnBgmSliderChanged(float value)
        {
            if (_updatingSliders) return;
            AudioManager.Instance?.SetBgmVolume(value);
        }

        private void OnSfxSliderChanged(float value)
        {
            if (_updatingSliders) return;
            AudioManager.Instance?.SetSfxVolume(value);
        }

        private void OnSensitivitySliderChanged(float value)
        {
            if (_updatingSliders) return;
            inputHandler?.SetSwipeSensitivity(value);
            if (settingsSensitivityValueText != null)
                settingsSensitivityValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private void OpenSettings()
        {
            SetActive(settingsPanel, true);
            RefreshAudioUI();
            RefreshControlsUI();
        }

        private void CloseSettings()
        {
            SetActive(settingsPanel, false);
        }

        private void TrySubscribe()
        {
            if (!_subscribedGame && GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                GameManager.Instance.OnDifficultyChanged += HandleDifficultyChanged;
                GameManager.Instance.OnGameOver += HandleGameOver;
                _subscribedGame = true;
            }

            if (!_subscribedAudio && AudioManager.Instance != null)
            {
                AudioManager.Instance.OnAudioSettingsChanged += RefreshAudioUI;
                _subscribedAudio = true;
            }

            if (!_subscribedInput)
            {
                if (inputHandler == null)
                    inputHandler = FindFirstObjectByType<InputHandler>();
                if (inputHandler != null)
                {
                    inputHandler.OnTouchControlsVisibilityChanged += HandleTouchControlsVisibility;
                    _subscribedInput = true;
                }
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedGame && GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                GameManager.Instance.OnDifficultyChanged -= HandleDifficultyChanged;
                GameManager.Instance.OnGameOver -= HandleGameOver;
                _subscribedGame = false;
            }

            if (_subscribedAudio && AudioManager.Instance != null)
            {
                AudioManager.Instance.OnAudioSettingsChanged -= RefreshAudioUI;
                _subscribedAudio = false;
            }

            if (_subscribedInput && inputHandler != null)
            {
                inputHandler.OnTouchControlsVisibilityChanged -= HandleTouchControlsVisibility;
                _subscribedInput = false;
            }
        }

        private void RefreshAll()
        {
            if (GameManager.Instance != null)
            {
                HandleDifficultyChanged(GameManager.Instance.CurrentDifficulty);
                HandleStateChanged(GameManager.Instance.State);
                HandleScoreChanged(GameManager.Instance.TotalScore, Mathf.FloorToInt(GameManager.Instance.DistanceTravelled));
                HandleCoinsChanged(GameManager.Instance.CoinCount);

                if (startHighScoreText != null)
                    startHighScoreText.text = $"BEST: {GameManager.Instance.HighScore}";
            }

            RefreshAudioUI();
            RefreshControlsUI();
        }

        private void RefreshAudioUI()
        {
            if (AudioManager.Instance == null) return;

            _updatingSliders = true;
            float bgm = AudioManager.Instance.BgmVolume;
            float sfx = AudioManager.Instance.SfxVolume;
            bool muted = AudioManager.Instance.IsMuted;

            if (settingsBgmSlider != null) settingsBgmSlider.value = bgm;
            if (pauseBgmSlider != null) pauseBgmSlider.value = bgm;
            if (settingsBgmValueText != null) settingsBgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
            if (pauseBgmValueText != null) pauseBgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";

            if (settingsSfxSlider != null) settingsSfxSlider.value = sfx;
            if (pauseSfxSlider != null) pauseSfxSlider.value = sfx;
            if (settingsSfxValueText != null) settingsSfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
            if (pauseSfxValueText != null) pauseSfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";

            if (muteButtonText != null) muteButtonText.text = muted ? "MUTE" : "SND";
            _updatingSliders = false;
        }

        private void RefreshControlsUI()
        {
            if (inputHandler == null) return;

            _updatingSliders = true;
            if (settingsSensitivitySlider != null)
                settingsSensitivitySlider.value = inputHandler.SwipeSensitivity;
            if (settingsSensitivityValueText != null)
                settingsSensitivityValueText.text = $"{Mathf.RoundToInt(inputHandler.SwipeSensitivity * 100f)}%";
            _updatingSliders = false;

            HandleTouchControlsVisibility(inputHandler.ShowOnScreenControls);
        }

        private void HandleTouchControlsVisibility(bool visible)
        {
            SetActive(touchControlsRoot, visible);
            if (touchControlsToggleText != null)
                touchControlsToggleText.text = visible ? "ON-SCREEN BUTTONS: ON" : "ON-SCREEN BUTTONS: OFF";
        }

        private void HandleDifficultyChanged(DifficultyLevel level)
        {
            SetButtonTint(easyButton, level == DifficultyLevel.Easy ? EasyActiveCol : InactiveDiffCol);
            SetButtonTint(normalButton, level == DifficultyLevel.Normal ? NormalActiveCol : InactiveDiffCol);
            SetButtonTint(hardButton, level == DifficultyLevel.Hard ? HardActiveCol : InactiveDiffCol);

            if (difficultyDescriptionText != null)
            {
                switch (level)
                {
                    case DifficultyLevel.Easy:
                        difficultyDescriptionText.text = "EASY — Slow speed • Fewer obstacles • 1.0x Score";
                        break;
                    case DifficultyLevel.Hard:
                        difficultyDescriptionText.text = "HARD — Fast chase • Dense ruins • 2.0x Score!";
                        break;
                    default:
                        difficultyDescriptionText.text = "NORMAL — Balanced speed • 1.5x Score";
                        break;
                }
            }

            if (hudDifficultyBadgeText != null)
            {
                hudDifficultyBadgeText.text = level.ToString().ToUpperInvariant();
                hudDifficultyBadgeText.color = level == DifficultyLevel.Easy
                    ? new Color(0.55f, 1.0f, 0.58f)
                    : (level == DifficultyLevel.Hard ? new Color(1.0f, 0.45f, 0.35f) : new Color(1.0f, 0.86f, 0.42f));
            }
        }

        private void HandleStateChanged(GameState state)
        {
            SetActive(startPanel, state == GameState.Ready);
            SetActive(hudPanel, state == GameState.Playing);
            SetActive(pausePanel, state == GameState.Paused);
            SetActive(gameOverPanel, state == GameState.GameOver);

            if (state != GameState.Ready)
            {
                SetActive(settingsPanel, false);
            }

            if (state == GameState.Paused)
            {
                RefreshAudioUI();
            }

            if (state == GameState.Ready && startHighScoreText != null && GameManager.Instance != null)
            {
                startHighScoreText.text = $"BEST: {GameManager.Instance.HighScore}";
            }
        }

        private void HandleScoreChanged(int totalScore, int distance)
        {
            if (scoreText != null) scoreText.text = $"{totalScore}";
            if (distanceText != null) distanceText.text = $"{distance} m";
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coinsText != null) coinsText.text = $"{coins}";
        }

        private void HandleGameOver()
        {
            if (GameManager.Instance == null) return;

            if (finalScoreText != null) finalScoreText.text = $"{GameManager.Instance.TotalScore}";
            if (finalCoinsText != null) finalCoinsText.text = $"{GameManager.Instance.CoinCount}";
            if (bestScoreText != null) bestScoreText.text = $"{GameManager.Instance.HighScore}";
            if (newBestBadge != null) newBestBadge.SetActive(GameManager.Instance.IsNewHighScore);
        }

        private static void SetButtonTint(Button btn, Color color)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = color;
        }

        private static void SetActive(GameObject go, bool value)
        {
            if (go != null) go.SetActive(value);
        }
    }
}
