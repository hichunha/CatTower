using System;
using UnityEngine;

namespace CatDogTD
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Starting Stats")]
        [SerializeField] private int startingGold = 220;
        [SerializeField] private int startingLives = 20;

        [Header("Level Progression")]
        [SerializeField] private string nextSceneName = "";

        [Header("Speed Settings")]
        [SerializeField] private float fastForwardMultiplier = 2f;

        [Header("Wave Settings")]
        [SerializeField, Min(1f)] private float waveDurationSeconds = 40f;

        public int Gold { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives => startingLives;
        public string NextSceneName => nextSceneName;
        public bool HasNextLevel => !string.IsNullOrEmpty(nextSceneName);
        public int LastEarnedCoins { get; private set; }
        public GameState CurrentState { get; private set; } = GameState.Preparing;
        public bool IsFastForward { get; private set; }
        public float WaveDurationSeconds => Mathf.Max(1f, waveDurationSeconds);

        public event Action<int> OnGoldChanged;
        public event Action<int, int> OnLivesChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action<bool> OnSpeedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Xác định màn từ tên scene trước khi dùng SelectedLevel (vàng, stage...).
            CampaignConfig.DetectLevelFromScene();

#if UNITY_EDITOR
            // Keep Game View playback, audio, and frame-based animations alive when
            // focus moves between the Editor and other windows. Player builds retain
            // their normal background behavior to avoid running the game off-screen.
            Application.runInBackground = true;
#endif

            var lvlInfo = CampaignConfig.GetLevelInfo(CampaignConfig.SelectedLevel);
            Gold = Mathf.Max(startingGold, lvlInfo.bonusStartGold);
            Lives = startingLives;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;

            Debug.Log($"[GameManager] Awake OK: Stage {CampaignConfig.SelectedLevel}/40, Gold={Gold}, Lives={Lives}");
        }

        private void Start()
        {
            Debug.Log($"[GameManager] Start: Gold subscribers={OnGoldChanged?.GetInvocationList()?.Length ?? 0}, Lives subscribers={OnLivesChanged?.GetInvocationList()?.Length ?? 0}");
            OnGoldChanged?.Invoke(Gold);
            OnLivesChanged?.Invoke(Lives, startingLives);
            OnGameStateChanged?.Invoke(CurrentState);
        }

        public bool CanAfford(int amount) => Gold >= amount;

        public bool SpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount;
            OnGoldChanged?.Invoke(Gold);
            return true;
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            OnGoldChanged?.Invoke(Gold);
        }

        public void DamageBase(int damage)
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.Defeat) return;

            SoundManager.Instance?.PlayBaseHit();
            Lives = Mathf.Max(0, Lives - Mathf.Max(1, damage));
            OnLivesChanged?.Invoke(Lives, startingLives);

            if (Lives <= 0)
            {
                SoundManager.Instance?.PlayDefeat();
                SetGameState(GameState.Defeat);
            }
        }

        public void TriggerDefeat()
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.Defeat) return;
            SoundManager.Instance?.PlayDefeat();
            SetGameState(GameState.Defeat);
        }

        public void StartPlaying()
        {
            if (CurrentState == GameState.Preparing)
            {
                SetGameState(GameState.Playing);
            }
        }

        public void TriggerVictory()
        {
            if (CurrentState != GameState.Defeat)
            {
                var lvlInfo = CampaignConfig.GetLevelInfo(CampaignConfig.SelectedLevel);
                CampaignConfig.MarkLevelCleared(CampaignConfig.SelectedLevel);
                LastEarnedCoins = lvlInfo.rewardCoins + Lives * 2;
                PlayerProgress.AddCoins(LastEarnedCoins);
                SoundManager.Instance?.PlayVictory();
                SetGameState(GameState.Victory);
            }
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Paused)
            {
                SetGameState(GameState.Playing);
                ApplyTimeScale();
            }
            else if (CurrentState == GameState.Playing || CurrentState == GameState.Preparing)
            {
                SetGameState(GameState.Paused);
                Time.timeScale = 0f;
            }
        }

        public void ToggleFastForward()
        {
            IsFastForward = !IsFastForward;
            ApplyTimeScale();
            OnSpeedChanged?.Invoke(IsFastForward);
        }

        public void ConfigureLevel(int gold, int lives, string nextScene)
        {
            startingGold = gold;
            startingLives = lives;
            Gold = gold;
            Lives = lives;
            nextSceneName = nextScene;
            OnGoldChanged?.Invoke(Gold);
            OnLivesChanged?.Invoke(Lives, startingLives);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            if (CampaignConfig.SelectedLevel < CampaignConfig.TotalLevels)
            {
                CampaignConfig.StartCampaignLevel(CampaignConfig.SelectedLevel + 1);
                return;
            }
            LoadingScreen.LoadScene("WorldMap");
        }

        public void LoadWorldMap()
        {
            Time.timeScale = 1f;
            LoadingScreen.LoadScene("WorldMap");
        }

        public void LoadLobby()
        {
            Time.timeScale = 1f;
            LoadingScreen.LoadScene("Lobby");
        }

        public void LoadLevel(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            Time.timeScale = 1f;
            LoadingScreen.LoadScene(sceneName);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            LoadingScreen.LoadScene(scene.name);
        }

        private void SetGameState(GameState newState)
        {
            CurrentState = newState;
            if (newState == GameState.Victory || newState == GameState.Defeat)
            {
                Time.timeScale = 0f;
            }
            else if (newState != GameState.Paused)
            {
                ApplyTimeScale();
            }
            OnGameStateChanged?.Invoke(CurrentState);
        }

        private void ApplyTimeScale()
        {
            Time.timeScale = IsFastForward ? fastForwardMultiplier : 1f;
        }
    }
}
