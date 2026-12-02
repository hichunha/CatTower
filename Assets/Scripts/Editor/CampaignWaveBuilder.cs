#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatDogTD.EditorTools
{
    /// <summary>Builds a separate, progressively tuned WaveData asset for each campaign stage.</summary>
    public static class CampaignWaveBuilder
    {
        private const string OutputFolder = "Assets/Resources/CampaignWaves";

        [MenuItem("Tools/CatDog TD/12. Build 40 Campaign Wave Data")]
        public static void BuildCampaignWaveData()
        {
            EnsureFolder("Assets/Resources", "CampaignWaves");
            WaveData level1Template = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level1_Waves.asset");
            WaveData level2Template = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Level2_Waves.asset");
            if (level1Template == null || level2Template == null || level1Template.waves == null || level2Template.waves == null ||
                level1Template.waves.Count == 0 || level2Template.waves.Count == 0)
            {
                Debug.LogError("[CampaignWaveBuilder] Need both Level1_Waves and Level2_Waves as stage templates.");
                return;
            }

            EnemyData[] enemies =
            {
                AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemy_RatWalker.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemy_RatArcher.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemy_RatFlyer.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemy_RatMage.asset"),
                AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemy_DogRiderMouse.asset")
            };

            for (int level = 1; level <= CampaignConfig.TotalLevels; level++)
            {
                // The first ten campaign scenes are copied from Level1/Level2 alternately.
                // Keep their wave count and lane layout aligned with the matching scene.
                WaveData template = level <= 10 && level % 2 == 1 ? level1Template : level2Template;
                string path = $"{OutputFolder}/CampaignLevel{level:D2}_Waves.asset";
                WaveData data = AssetDatabase.LoadAssetAtPath<WaveData>(path);
                // Keep authored per-stage wave counts and enemy quantities intact.
                // This builder only fills missing assets; it must not flatten the campaign back to templates.
                if (data != null && data.waves != null && data.waves.Count > 0)
                    continue;
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<WaveData>();
                    AssetDatabase.CreateAsset(data, path);
                }

                int availableEnemyCount = level < 4 ? 2 : level < 7 ? 3 : level < 11 ? 4 : enemies.Length;
                float progress = (level - 1) / 39f;
                data.waves = new List<WaveEntry>(template.waves.Count);
                for (int waveIndex = 0; waveIndex < template.waves.Count; waveIndex++)
                {
                    WaveEntry sourceWave = template.waves[waveIndex];
                    var wave = new WaveEntry
                    {
                        waveName = $"Stage {level} - Wave {waveIndex + 1}",
                        bonusGoldOnClear = Mathf.RoundToInt(sourceWave.bonusGoldOnClear * (1f + progress * 0.8f)),
                        groups = new List<WaveSpawnGroup>()
                    };

                    if (sourceWave.groups != null)
                    {
                        for (int groupIndex = 0; groupIndex < sourceWave.groups.Count; groupIndex++)
                        {
                            WaveSpawnGroup sourceGroup = sourceWave.groups[groupIndex];
                            if (sourceGroup == null) continue;
                            int enemyIndex = (level + waveIndex + groupIndex) % availableEnemyCount;
                            EnemyData enemy = enemies[enemyIndex];
                            if (enemy == null) continue;

                            wave.groups.Add(new WaveSpawnGroup
                            {
                                enemyData = enemy,
                                count = Mathf.Max(1, Mathf.RoundToInt(sourceGroup.count * (1f + progress * 1.4f + waveIndex * 0.035f))),
                                spawnInterval = Mathf.Max(0.35f, sourceGroup.spawnInterval * (1f - progress * 0.12f)),
                                delayBeforeGroup = sourceGroup.delayBeforeGroup,
                                laneIndex = sourceGroup.laneIndex,
                                hpMultiplier = 1f + progress * 0.25f + waveIndex * 0.025f
                            });
                        }
                    }
                    data.waves.Add(wave);
                }
                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CampaignWaveBuilder] Built 40 distinct campaign WaveData assets in Resources/CampaignWaves.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
