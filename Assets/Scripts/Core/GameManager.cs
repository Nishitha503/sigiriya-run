using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SigiriyaRun.Core
{
    public enum GameState
    {
        Ready,
        Playing,
        Paused,
        GameOver
    }

    public enum DifficultyLevel
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    public class GameManager : MonoBehaviour
    {
        private const string HighScoreKey = "SigiriyaRun_HighScore";
        private const string DifficultyKey = "SigiriyaRun_Difficulty";

        public static GameManager Instance { get; private set; }

        [Header("Run Speed Settings (Active Difficulty Overrides)")]
        [SerializeField] private float startSpeed = 13f;
        [SerializeField] private float maxSpeed = 28f;
        [SerializeField] private float speedIncreaseRate = 0.25f;

        [Header("Scoring Settings")]
        [SerializeField] private float pointsPerMeter = 1f;
        [SerializeField] private int coinScoreBonus = 10;

        public GameState State { get; private set; } = GameState.Ready;
        public DifficultyLevel CurrentDifficulty { get; private set; } = DifficultyLevel.Normal;
        public float ObstacleDifficultyScale { get; private set; } = 0.85f;
        public float ScoreMultiplier { get; private set; } = 1.5f;

        public float CurrentRunSpeed { get; private set; }
        public float DistanceTravelled { get; private set; }
        public int CoinCount { get; private set; }
        public int TotalScore { get; private set; }
        public int HighScore { get; private set; }
        public bool IsNewHighScore { get; private set; }

        public float StartSpeed => startSpeed;
        public float MaxSpeed => maxSpeed;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int> OnScoreChanged;
        public event Action<int> OnCoinsChanged;
        public event Action<DifficultyLevel> OnDifficultyChanged;
        public event Action OnGameOver;

        private float _startZ;
        private bool _hasStartZ;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
#if UNITY_ANDROID || UNITY_IOS
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);

            int savedDiff = PlayerPrefs.GetInt(DifficultyKey, (int)DifficultyLevel.Normal);
            CurrentDifficulty = (DifficultyLevel)Mathf.Clamp(savedDiff, 0, 2);
            ApplyDifficultySettings();

            CurrentRunSpeed = startSpeed;
            State = GameState.Ready;
        }

        private void Start()
        {
            OnDifficultyChanged?.Invoke(CurrentDifficulty);
            OnStateChanged?.Invoke(State);
            OnScoreChanged?.Invoke(TotalScore, Mathf.FloorToInt(DistanceTravelled));
            OnCoinsChanged?.Invoke(CoinCount);
        }

        private void Update()
        {
            if (State != GameState.Playing)
                return;

            CurrentRunSpeed = Mathf.Min(maxSpeed, CurrentRunSpeed + speedIncreaseRate * Time.deltaTime);
        }

        public void SetDifficulty(DifficultyLevel level)
        {
            CurrentDifficulty = level;
            PlayerPrefs.SetInt(DifficultyKey, (int)level);
            PlayerPrefs.Save();

            ApplyDifficultySettings();
            if (State == GameState.Ready)
            {
                CurrentRunSpeed = startSpeed;
            }

            OnDifficultyChanged?.Invoke(CurrentDifficulty);
        }

        private void ApplyDifficultySettings()
        {
            switch (CurrentDifficulty)
            {
                case DifficultyLevel.Easy:
                    startSpeed = 10f;
                    maxSpeed = 20f;
                    speedIncreaseRate = 0.14f;
                    ObstacleDifficultyScale = 0.45f;
                    ScoreMultiplier = 1.0f;
                    break;

                case DifficultyLevel.Hard:
                    startSpeed = 16.5f;
                    maxSpeed = 36f;
                    speedIncreaseRate = 0.40f;
                    ObstacleDifficultyScale = 1.25f;
                    ScoreMultiplier = 2.0f;
                    break;

                case DifficultyLevel.Normal:
                default:
                    startSpeed = 13f;
                    maxSpeed = 28f;
                    speedIncreaseRate = 0.25f;
                    ObstacleDifficultyScale = 0.85f;
                    ScoreMultiplier = 1.5f;
                    break;
            }
        }

        public void StartGame()
        {
            if (State == GameState.Playing)
                return;

            if (State == GameState.Paused)
            {
                ResumeGame();
                return;
            }

            ApplyDifficultySettings();
            Time.timeScale = 1f;
            CurrentRunSpeed = startSpeed;
            DistanceTravelled = 0f;
            CoinCount = 0;
            TotalScore = 0;
            IsNewHighScore = false;
            _hasStartZ = false;

            SetState(GameState.Playing);
            OnScoreChanged?.Invoke(TotalScore, 0);
            OnCoinsChanged?.Invoke(CoinCount);
        }

        public void ReportDistance(float playerZ)
        {
            if (State != GameState.Playing)
                return;

            if (!_hasStartZ)
            {
                _startZ = playerZ;
                _hasStartZ = true;
            }

            float dist = Mathf.Max(0f, playerZ - _startZ);
            if (dist > DistanceTravelled)
            {
                DistanceTravelled = dist;
                RecalculateScore();
            }
        }

        public void AddCoin(int amount = 1)
        {
            if (State != GameState.Playing || amount <= 0)
                return;

            CoinCount += amount;
            OnCoinsChanged?.Invoke(CoinCount);
            RecalculateScore();
        }

        public void TriggerGameOver()
        {
            if (State == GameState.GameOver || State == GameState.Ready)
                return;

            Time.timeScale = 1f;
            CurrentRunSpeed = 0f;

            if (TotalScore > HighScore)
            {
                HighScore = TotalScore;
                IsNewHighScore = true;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
                PlayerPrefs.Save();
            }

            SetState(GameState.GameOver);
            OnGameOver?.Invoke();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                Time.timeScale = 0f;
                SetState(GameState.Paused);
            }
            else if (State == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused)
                return;

            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        private void RecalculateScore()
        {
            int rawScore = Mathf.FloorToInt(DistanceTravelled * pointsPerMeter) + (CoinCount * coinScoreBonus);
            TotalScore = Mathf.RoundToInt(rawScore * ScoreMultiplier);
            OnScoreChanged?.Invoke(TotalScore, Mathf.FloorToInt(DistanceTravelled));
        }

        private void SetState(GameState newState)
        {
            if (State == newState)
                return;

            State = newState;
            OnStateChanged?.Invoke(State);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Time.timeScale = 1f;
        }
    }
}
