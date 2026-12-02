using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatDogTD
{
    public class WaveSpawner : MonoBehaviour
    {
        private sealed class SpawnGroupState
        {
            public WaveSpawnGroup Group;
            public PathManager.Lane Lane;
            public int RemainingCount;
            public float SpawnInterval;
            public float NextSpawnTime;
        }

        public static WaveSpawner Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        [Header("Config")]
        [SerializeField] private WaveData waveConfig;
        [SerializeField] private Enemy enemyPrefab;
        [SerializeField] private float waveCountdownSeconds = 10f;
        [SerializeField] private bool enableAutoWaveCountdown = true;
        [SerializeField] private int earlyCallBonusGold = 15;

        public int CurrentWaveIndex { get; private set; } = -1;
        public int TotalWaves => waveConfig != null ? waveConfig.waves.Count : 0;
        public bool IsSpawning { get; private set; }
        public float CountdownRemaining { get; private set; }
        public float TimeBetweenWaves => waveCountdownSeconds > 0.5f ? waveCountdownSeconds : 10f;
        public bool IsCountingDown => isCountingDown;
        public bool CanCallNextWave => !IsSpawning && waveConfig != null && CurrentWaveIndex + 1 < waveConfig.waves.Count &&
            (CurrentWaveIndex < 0 || (!waveTimerActive && waveTimerRemaining <= 0f));

        public event Action<int, int> OnWaveChanged;
        public event Action<bool> OnCanCallNextWaveChanged;
        public event Action<float> OnWaveCountdownChanged;

        private bool isCountingDown;
        private bool waveTimerActive;
        private bool waveCompletionHandled;
        private float waveTimerRemaining;
        private readonly List<SpawnGroupState> pendingCarryover = new List<SpawnGroupState>();
        private List<SpawnGroupState> activeSpawnGroups;
        private Coroutine activeSpawnCoroutine;
        private EnemyData[] bossRoster = System.Array.Empty<EnemyData>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            bossRoster = Resources.LoadAll<EnemyData>("Bosses");
            System.Array.Sort(bossRoster, (a, b) => a.bossOrder.CompareTo(b.bossOrder));
        }

        private void Start()
        {
            AutoDetectLevelFromScene();
            LoadCampaignWaveConfig();
            OnWaveChanged?.Invoke(0, TotalWaves);
            OnCanCallNextWaveChanged?.Invoke(TotalWaves > 0);
        }

        private void LoadCampaignWaveConfig()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool isCampaignScene = sceneName.StartsWith("CampaignLevel", StringComparison.OrdinalIgnoreCase);
            bool isStandaloneCampaignLevel = sceneName.StartsWith("Level", StringComparison.OrdinalIgnoreCase) && CampaignConfig.SelectedLevel >= 3;
            if (!isCampaignScene && !isStandaloneCampaignLevel) return;

            WaveData campaignWaves = Resources.Load<WaveData>($"CampaignWaves/CampaignLevel{CampaignConfig.SelectedLevel:D2}_Waves");
            if (campaignWaves != null)
                waveConfig = campaignWaves;
            else
            {
                waveConfig = null;
                Debug.LogError($"[WaveSpawner] Khong co WaveData rieng cho man {CampaignConfig.SelectedLevel}; khong dung data cua man mau.");
            }
        }

        private void AutoDetectLevelFromScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.StartsWith("Level"))
            {
                if (int.TryParse(sceneName.Substring(5), out int levelNum))
                    CampaignConfig.SelectedLevel = levelNum;
            }
            else if (sceneName.StartsWith("CampaignLevel"))
            {
                if (int.TryParse(sceneName.Substring(13), out int levelNum))
                    CampaignConfig.SelectedLevel = levelNum;
            }
        }

        private void Update()
        {
            if (isCountingDown)
            {
                CountdownRemaining -= Time.deltaTime;
                OnWaveCountdownChanged?.Invoke(Mathf.Max(0f, CountdownRemaining));
                if (CountdownRemaining <= 0f)
                {
                    isCountingDown = false;
                    OnWaveCountdownChanged?.Invoke(0f);
                    StartNextWaveInternal(calledEarly: false, preferredLaneIndex: -1);
                }
                return;
            }

            if (waveTimerActive)
            {
                waveTimerRemaining = Mathf.Max(0f, waveTimerRemaining - Time.deltaTime);
                if (waveTimerRemaining <= 0f)
                {
                    waveTimerActive = false;
                    StopCurrentWaveSpawningAndCarryOver();
                    OnWaveTimerExpired();
                }
            }

            // The final wave still ends only after all enemies have been defeated.
            if (CurrentWaveIndex >= 0 && !waveTimerActive && !IsSpawning && CurrentWaveIndex == TotalWaves - 1 &&
                waveTimerRemaining <= 0f && !waveCompletionHandled && Enemy.ActiveEnemies.Count == 0)
            {
                waveCompletionHandled = true;
                if (GameManager.Instance != null)
                    GameManager.Instance.TriggerVictory();
            }
        }

        public void SetWaveConfig(WaveData config)
        {
            waveConfig = config;
            OnWaveChanged?.Invoke(Mathf.Max(0, CurrentWaveIndex + 1), TotalWaves);
            OnCanCallNextWaveChanged?.Invoke(CanCallNextWave);
        }

        public bool HasEnemiesOnLaneInNextWave(int laneIndex)
        {
            if (!CanCallNextWave || PathManager.Instance == null || laneIndex < 0)
                return false;

            PathManager.Lane lane = PathManager.Instance.GetLane(laneIndex, preferFlying: false);
            if (lane == null || lane.isFlyingLane) return false;

            int nextWaveIndex = CurrentWaveIndex + 1;
            WaveEntry nextWave = waveConfig.waves[nextWaveIndex];
            if (nextWave == null) return false;

            if (nextWave.groups != null)
            {
                foreach (WaveSpawnGroup group in nextWave.groups)
                {
                    if (group == null || group.enemyData == null || group.enemyData.isFlying) continue;
                    if (group.laneIndex == laneIndex) return true;
                }
            }

            if (nextWaveIndex == TotalWaves - 1)
            {
                int bossCount = GetBossCountForLevel(CampaignConfig.SelectedLevel);
                for (int i = 0; i < bossCount; i++)
                    if (PathManager.Instance.GetGroundLaneFrom(-1, i) == PathManager.Instance.GetLane(laneIndex, preferFlying: false))
                        return true;
            }

            return false;
        }

        public void StartNextWave()
        {
            StartNextWave(preferredLaneIndex: -1);
        }

        public void StartNextWave(int preferredLaneIndex)
        {
            StartNextWaveInternal(calledEarly: isCountingDown, preferredLaneIndex: preferredLaneIndex);
        }

        private void StartNextWaveInternal(bool calledEarly, int preferredLaneIndex)
        {
            if (IsSpawning || !CanCallNextWave)
            {
                Debug.Log("[WaveSpawner] Đang có đợt quái, chưa thể gọi đợt mới.");
                return;
            }
            if (waveConfig == null)
            {
                Debug.LogError("[WaveSpawner] waveConfig == null! Chưa gán WaveData cho WaveSpawner.");
                return;
            }
            if (enemyPrefab == null)
            {
                Debug.LogError("[WaveSpawner] enemyPrefab == null! Chưa gán Enemy.prefab cho WaveSpawner.");
                return;
            }
            if (CurrentWaveIndex + 1 >= waveConfig.waves.Count) return;

            if (isCountingDown)
            {
                isCountingDown = false;
                CountdownRemaining = 0f;
                OnWaveCountdownChanged?.Invoke(0f);
                if (calledEarly && earlyCallBonusGold > 0 && GameManager.Instance != null)
                {
                    GameManager.Instance.AddGold(earlyCallBonusGold);
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartPlaying();
            }

            CurrentWaveIndex++;
            // Set the wave state before notifying listeners. Skull buttons query
            // CanCallNextWave while handling this event and must see the wave as active.
            IsSpawning = true;
            waveTimerRemaining = GameManager.Instance != null ? GameManager.Instance.WaveDurationSeconds : 40f;
            waveTimerActive = true;
            waveCompletionHandled = false;
            Debug.Log($"[WaveSpawner] Bắt đầu Đợt {CurrentWaveIndex + 1}/{TotalWaves}");
            SoundManager.Instance?.PlayWaveHorn();
            OnWaveChanged?.Invoke(CurrentWaveIndex + 1, TotalWaves);
            OnCanCallNextWaveChanged?.Invoke(false);

            Coroutine routine = StartCoroutine(SpawnWaveRoutine(waveConfig.waves[CurrentWaveIndex], preferredLaneIndex));
            if (IsSpawning)
                activeSpawnCoroutine = routine;
        }

        private IEnumerator SpawnWaveRoutine(WaveEntry wave, int preferredLaneIndex)
        {
            IsSpawning = true;
            CampaignLevelInfo levelInfo = CampaignConfig.GetLevelInfo(CampaignConfig.SelectedLevel);

            var spawnGroups = new List<SpawnGroupState>();
            float waveStartTime = Time.time;
            List<WaveSpawnGroup> configuredGroups = GetGroupsWithPreferredLaneFirst(wave, preferredLaneIndex);
            if (configuredGroups == null) configuredGroups = new List<WaveSpawnGroup>();
            foreach (WaveSpawnGroup group in configuredGroups)
            {
                if (group == null || group.enemyData == null) continue;

                PathManager.Lane lane = PathManager.Instance != null
                    ? PathManager.Instance.GetLane(group.laneIndex, group.enemyData.isFlying)
                    : null;

                int scaledCount = Mathf.Max(1, Mathf.CeilToInt(group.count * levelInfo.enemyCountScale));
                float scaledInterval = group.spawnInterval / Mathf.Max(1f, levelInfo.enemySpawnRateScale);
                spawnGroups.Add(new SpawnGroupState
                {
                    Group = group,
                    Lane = lane,
                    RemainingCount = scaledCount,
                    SpawnInterval = Mathf.Max(0.1f, scaledInterval),
                    NextSpawnTime = waveStartTime + (group.enemyData.isFlying || group.laneIndex != preferredLaneIndex
                        ? Mathf.Max(0f, group.delayBeforeGroup)
                        : 0f)
                });
            }

            // Unspawned enemies from the previous wave join this wave's queue.
            if (pendingCarryover.Count > 0)
            {
                foreach (SpawnGroupState carryover in pendingCarryover)
                    carryover.NextSpawnTime = waveStartTime;
                spawnGroups.InsertRange(0, pendingCarryover);
                pendingCarryover.Clear();
            }
            activeSpawnGroups = spawnGroups;

            EnemyData lastSpawnedType = null;
            float nextWaveSpawnTime = waveStartTime;
            while (spawnGroups.Exists(state => state.RemainingCount > 0))
            {
                float currentTime = Time.time;
                var readyGroups = new List<SpawnGroupState>();
                float nextGroupSpawnTime = float.PositiveInfinity;
                foreach (SpawnGroupState state in spawnGroups)
                {
                    if (state.RemainingCount <= 0) continue;
                    if (state.NextSpawnTime <= currentTime)
                        readyGroups.Add(state);
                    else
                        nextGroupSpawnTime = Mathf.Min(nextGroupSpawnTime, state.NextSpawnTime);
                }

                if (readyGroups.Count > 0 && currentTime >= nextWaveSpawnTime)
                {
                    SpawnGroupState selected;
                    if (lastSpawnedType == null)
                    {
                        selected = readyGroups[0];
                    }
                    else
                    {
                        var differentTypes = readyGroups.FindAll(state => state.Group.enemyData != lastSpawnedType);
                        List<SpawnGroupState> choices = differentTypes.Count > 0 ? differentTypes : readyGroups;
                        selected = choices[UnityEngine.Random.Range(0, choices.Count)];
                    }

                    SpawnSingleEnemy(selected.Group.enemyData, selected.Lane, selected.Group.hpMultiplier);
                    selected.RemainingCount--;
                    selected.NextSpawnTime = currentTime + selected.SpawnInterval;
                    lastSpawnedType = selected.Group.enemyData;
                    nextWaveSpawnTime = currentTime + selected.SpawnInterval;
                    yield return null;
                    continue;
                }

                float resumeAt = Mathf.Max(nextWaveSpawnTime, nextGroupSpawnTime);
                if (readyGroups.Count > 0)
                    resumeAt = nextWaveSpawnTime;
                if (float.IsPositiveInfinity(resumeAt))
                    break;

                yield return new WaitForSeconds(Mathf.Max(0.01f, resumeAt - currentTime));
            }

            if (CurrentWaveIndex == TotalWaves - 1)
            {
                var bosses = GetBossesForLevel(CampaignConfig.SelectedLevel);
                for (int i = 0; i < bosses.Count; i++)
                {
                    PathManager.Lane bossLane = PathManager.Instance != null
                        ? PathManager.Instance.GetGroundLaneFrom(preferredLaneIndex, i)
                        : null;
                    Debug.Log($"[WaveSpawner] Gọi boss: {bosses[i].enemyName} ({i + 1}/{bosses.Count})");
                    SpawnSingleEnemy(bosses[i], bossLane, levelInfo.bossHpMultiplier);
                    yield return new WaitForSeconds(1.2f);
                }
            }

            IsSpawning = false;
            activeSpawnGroups = null;
            activeSpawnCoroutine = null;
            if (!waveTimerActive && waveTimerRemaining <= 0f)
                OnWaveTimerExpired();
        }

        private void StopCurrentWaveSpawningAndCarryOver()
        {
            // The final wave has no following wave to receive its remaining enemies.
            if (CurrentWaveIndex < 0 || CurrentWaveIndex >= TotalWaves - 1 || !IsSpawning)
                return;

            if (activeSpawnGroups != null)
            {
                foreach (SpawnGroupState state in activeSpawnGroups)
                {
                    if (state.RemainingCount > 0)
                        pendingCarryover.Add(state);
                }
            }

            if (activeSpawnCoroutine != null)
                StopCoroutine(activeSpawnCoroutine);

            activeSpawnCoroutine = null;
            activeSpawnGroups = null;
            IsSpawning = false;
            Debug.Log($"[WaveSpawner] Hết giờ wave {CurrentWaveIndex + 1}; chuyển {pendingCarryover.Sum(state => state.RemainingCount)} quái chưa spawn sang wave kế tiếp.");
        }

        private List<WaveSpawnGroup> GetGroupsWithPreferredLaneFirst(WaveEntry wave, int preferredLaneIndex)
        {
            var ordered = new List<WaveSpawnGroup>();
            if (wave == null || wave.groups == null) return ordered;
            if (preferredLaneIndex < 0)
            {
                ordered.AddRange(wave.groups);
                return ordered;
            }

            foreach (WaveSpawnGroup group in wave.groups)
            {
                if (group != null && group.enemyData != null && !group.enemyData.isFlying &&
                    group.laneIndex == preferredLaneIndex)
                    ordered.Add(group);
            }

            foreach (WaveSpawnGroup group in wave.groups)
            {
                if (group != null && !ordered.Contains(group))
                    ordered.Add(group);
            }

            return ordered;
        }

        private List<EnemyData> GetBossesForLevel(int level)
        {
            if (level == 5)
            {
                var ratBoss = bossRoster?.FirstOrDefault(b => b != null && b.enemyName != null && b.enemyName.Contains("RatBoss"));
                if (ratBoss != null)
                    return new List<EnemyData> { ratBoss };
                // Fallback: tìm theo bossOrder = 4 (RatBoss)
                ratBoss = bossRoster?.FirstOrDefault(b => b != null && b.bossOrder == 4);
                if (ratBoss != null)
                    return new List<EnemyData> { ratBoss };
                Debug.LogError("[WaveSpawner] Không tìm thấy RatBoss trong Resources/Bosses. Hãy chạy Tools > CatDog TD > 11. Build Boss Assets & Animations.");
                return new List<EnemyData>();
            }

            int bossCount = GetBossCountForLevel(level);
            if (bossCount == 0)
            {
                if (level % 5 == 0 && (bossRoster == null || bossRoster.Length == 0))
                    Debug.LogError("[WaveSpawner] Chưa có boss trong Resources/Bosses. Hãy chạy Tools > CatDog TD > 11. Build Boss Assets & Animations.");
                return new List<EnemyData>();
            }

            var selected = new List<EnemyData>(bossCount);
            int leadOrder = level == 5 ? 4 : (level == 40 ? 0 : ((level / 5) - 2) % bossRoster.Length);
            if (leadOrder < 0) leadOrder += bossRoster.Length;
            for (int i = 0; i < bossCount; i++)
            {
                int order = (leadOrder + i) % bossRoster.Length;
                EnemyData boss = bossRoster.FirstOrDefault(b => b != null && b.bossOrder == order);
                if (boss != null) selected.Add(boss);
            }
            return selected;
        }

        private int GetBossCountForLevel(int level)
        {
            if (level % 5 != 0 || bossRoster == null || bossRoster.Length == 0) return 0;

            int count = level == 25 ? 2 : (level == 30 || level == 35 ? 3 : 1);
            if (level == 40) count = bossRoster.Length;
            return Mathf.Min(count, bossRoster.Length);
        }

        private void SpawnSingleEnemy(EnemyData data, PathManager.Lane lane, float hpMultiplier)
        {
            if (enemyPrefab == null || data == null) return;
            Vector3 spawnPos = Vector3.zero;
            if (lane != null && lane.GetPoints().Count > 0)
            {
                spawnPos = lane.GetPoints()[0];
            }

            float campaignScale = CampaignConfig.GetLevelInfo(CampaignConfig.SelectedLevel).enemyHpScale;
            Enemy enemy = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
            enemy.Initialize(data, lane, hpMultiplier * campaignScale);
        }

        private void OnWaveTimerExpired()
        {
            if (waveConfig == null || IsSpawning || CurrentWaveIndex < 0) return;

            WaveEntry finishedWave = waveConfig.waves[CurrentWaveIndex];
            if (GameManager.Instance != null && finishedWave.bonusGoldOnClear > 0)
            {
                GameManager.Instance.AddGold(finishedWave.bonusGoldOnClear);
            }

            if (CurrentWaveIndex + 1 >= waveConfig.waves.Count)
            {
                // Keep the last wave active until its enemies are defeated.
                if (!IsSpawning && Enemy.ActiveEnemies.Count == 0 && GameManager.Instance != null)
                {
                    waveCompletionHandled = true;
                    GameManager.Instance.TriggerVictory();
                }
            }
            else if (!IsSpawning)
            {
                OnCanCallNextWaveChanged?.Invoke(true);
            }
        }
    }
}
