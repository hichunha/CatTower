using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    [Serializable]
    public class WaveSpawnGroup
    {
        public EnemyData enemyData;
        public int count = 5;
        public float spawnInterval = 0.9f;
        public float delayBeforeGroup = 0f;
        public int laneIndex = 0;
        public float hpMultiplier = 1f;
    }

    [Serializable]
    public class WaveEntry
    {
        public string waveName = "Đợt 1";
        public int bonusGoldOnClear = 30;
        public List<WaveSpawnGroup> groups = new List<WaveSpawnGroup>();
    }

    [CreateAssetMenu(fileName = "LevelWaves", menuName = "CatDog TD/Level Wave Config")]
    public class WaveData : ScriptableObject
    {
        public List<WaveEntry> waves = new List<WaveEntry>();
    }
}
