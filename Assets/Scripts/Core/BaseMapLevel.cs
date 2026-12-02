using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatDogTD
{
    /// <summary>
    /// Base OOP class for any Map / Level scene.
    /// Inherit this class when creating new custom maps (Map 3, Map 4...) to reuse
    /// level setup, camera bounds, wave config, and next-level progression.
    /// </summary>
    public class BaseMapLevel : MonoBehaviour
    {
        [Header("Level Info")]
        [SerializeField] protected int levelNumber = 1;
        [SerializeField] protected string levelDisplayName = "Màn 1: Pháo Đài Ngọc";
        [SerializeField] protected string nextSceneName = "Level2";

        [Header("Level Economy & Waves")]
        [SerializeField] protected int startingGold = 220;
        [SerializeField] protected int startingLives = 20;
        [SerializeField] protected WaveData waveConfig;

        [Header("Map Bounds & References")]
        [SerializeField] protected Vector2 mapMinBounds = new Vector2(-8.36f, -4.705f);
        [SerializeField] protected Vector2 mapMaxBounds = new Vector2(8.36f, 4.705f);
        [SerializeField] protected Transform towerSpotsRoot;
        [SerializeField] private Sprite buildPadSprite;
        [SerializeField] private TextAsset towerSpotLayoutJson;

        private static readonly Regex LayoutSizePattern = new Regex(
            "\"map_size\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]",
            RegexOptions.Compiled);
        private static readonly Regex LayoutSpotsPattern = new Regex(
            "\"spots\"\\s*:\\s*\\[(.*?)\\]\\s*,\\s*\"removed_spots\"",
            RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex LayoutPointPattern = new Regex(
            "\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]",
            RegexOptions.Compiled);

        public int LevelNumber => levelNumber;
        public string LevelDisplayName => levelDisplayName;
        public string NextSceneName => nextSceneName;

        protected virtual void Start()
        {
            OnLevelInitialize();
        }

        /// <summary>
        /// Override in derived map classes to add custom weather, bosses, or scripted events.
        /// </summary>
        public virtual void OnLevelInitialize()
        {
            ApplyCampaignTowerSpotVariation();
            ApplyTowerSpotLayout();
            ApplyBuildPadVisuals();

            WaveData selectedWaveConfig = waveConfig;
            if (levelNumber >= 3)
            {
                selectedWaveConfig = Resources.Load<WaveData>($"CampaignWaves/CampaignLevel{levelNumber:D2}_Waves");
                if (selectedWaveConfig == null)
                    Debug.LogError($"[{nameof(BaseMapLevel)}] Missing WaveData for level {levelNumber}; refusing to use a template level's waves.");
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ConfigureLevel(startingGold, startingLives, nextSceneName);
            }

            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.SetWaveConfig(selectedWaveConfig);
            }
        }

        private void ApplyTowerSpotLayout()
        {
            if (towerSpotLayoutJson == null) return;
            if (!TryReadTowerSpotLayout(towerSpotLayoutJson.text, out int mapWidth, out int mapHeight, out Vector2[] pixelPositions))
            {
                Debug.LogError($"[{nameof(BaseMapLevel)}] Could not read tower spot layout from '{towerSpotLayoutJson.name}'.");
                return;
            }

            var spots = GetAllTowerSpots();
            spots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (spots.Count < pixelPositions.Length)
            {
                Debug.LogError($"[{nameof(BaseMapLevel)}] Layout has {pixelPositions.Length} spots, but only {spots.Count} TowerSpots exist.");
                return;
            }

            float mapWidthWorld = mapMaxBounds.x - mapMinBounds.x;
            float mapHeightWorld = mapMaxBounds.y - mapMinBounds.y;
            for (int i = 0; i < spots.Count; i++)
            {
                TowerSpot spot = spots[i];
                bool hasPad = i < pixelPositions.Length;
                spot.gameObject.SetActive(hasPad);
                if (!hasPad) continue;

                Vector2 pixel = pixelPositions[i];
                spot.transform.position = new Vector3(
                    mapMinBounds.x + pixel.x / mapWidth * mapWidthWorld,
                    mapMaxBounds.y - pixel.y / mapHeight * mapHeightWorld,
                    spot.transform.position.z);
            }
        }

        private static bool TryReadTowerSpotLayout(string json, out int mapWidth, out int mapHeight, out Vector2[] pixelPositions)
        {
            mapWidth = 0;
            mapHeight = 0;
            pixelPositions = null;
            if (string.IsNullOrEmpty(json)) return false;

            Match sizeMatch = LayoutSizePattern.Match(json);
            Match spotsMatch = LayoutSpotsPattern.Match(json);
            if (!sizeMatch.Success || !spotsMatch.Success) return false;

            mapWidth = int.Parse(sizeMatch.Groups[1].Value);
            mapHeight = int.Parse(sizeMatch.Groups[2].Value);
            if (mapWidth <= 0 || mapHeight <= 0) return false;

            MatchCollection points = LayoutPointPattern.Matches(spotsMatch.Groups[1].Value);
            if (points.Count == 0) return false;

            pixelPositions = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                pixelPositions[i] = new Vector2(
                    int.Parse(points[i].Groups[1].Value),
                    int.Parse(points[i].Groups[2].Value));
            }
            return true;
        }

        private void ApplyBuildPadVisuals()
        {
            if (buildPadSprite == null) return;
            if (towerSpotsRoot == null)
                towerSpotsRoot = GameObject.Find("TowerSpots")?.transform;

            if (towerSpotsRoot == null)
            {
                Debug.LogWarning($"[{nameof(BaseMapLevel)}] Build-pad sprite is set, but the TowerSpots root was not found.");
                return;
            }

            var spots = GetAllTowerSpots();
            for (int i = 0; i < spots.Count; i++)
            {
                if (spots[i] != null)
                    spots[i].SetBuildPadVisual(buildPadSprite);
            }
        }

        private void ApplyCampaignTowerSpotVariation()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (!sceneName.StartsWith("CampaignLevel", System.StringComparison.OrdinalIgnoreCase)) return;

            Transform spots = towerSpotsRoot != null ? towerSpotsRoot : GameObject.Find("TowerSpots")?.transform;
            if (spots == null) return;
            for (int i = 0; i < spots.childCount; i++)
            {
                Transform spot = spots.GetChild(i);
                float phase = levelNumber * 1.71f + i * 2.37f;
                Vector3 p = spot.position;
                p.x = Mathf.Clamp(p.x + Mathf.Sin(phase) * 0.22f, mapMinBounds.x + 0.5f, mapMaxBounds.x - 0.5f);
                p.y = Mathf.Clamp(p.y + Mathf.Cos(phase * 0.83f) * 0.22f, mapMinBounds.y + 0.5f, mapMaxBounds.y - 0.5f);
                spot.position = p;
            }
        }

        public virtual void OnWaveStarted(int waveIndex) { }
        public virtual void OnLevelVictory() { }
        public virtual void OnLevelDefeat() { }

        public void SetWaveConfig(WaveData config)
        {
            waveConfig = config;
        }

        public List<TowerSpot> GetAllTowerSpots()
        {
            var result = new List<TowerSpot>();
            if (towerSpotsRoot == null) return result;
            towerSpotsRoot.GetComponentsInChildren(true, result);
            return result;
        }
    }
}
