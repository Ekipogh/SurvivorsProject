using System;
using UnityEngine;

[CreateAssetMenu(fileName = "BattleSpawnSchedule", menuName = "Scriptable Objects/Battle Spawn Schedule")]
public class BattleSpawnSchedule : ScriptableObject
{
    [Serializable]
    public class BattleSettings
    {
        [Min(1)] public int RequiredKills = 10;
        [Min(1)] public int MaxEnemies = 5;
        [Min(0.01f)] public float SpawnInterval = 2f;
        [Min(0f)] public float MinimumRadius = 10f;
        [Min(0f)] public float MaximumRadius = 15f;
    }

    [SerializeField] private BattleSettings[] battles = { new BattleSettings() };

    public BattleSettings GetSettings(int completedBattles)
    {
        if (battles == null || battles.Length == 0)
            return null;

        return battles[Mathf.Clamp(completedBattles, 0, battles.Length - 1)];
    }
}
