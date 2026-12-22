using UnityEngine;

[CreateAssetMenu(fileName = "GameStats", menuName = "Scriptable Objects/GameStats")]
public class GameStats : ScriptableObject
{
    public int EnemyKills;
    public int KillsRequired;
    public float BattleTime;
    [UnityEngine.Serialization.FormerlySerializedAs("DamageDelt")]
    public float DamageDealt;
    public float DamageReceived;
    public float HealingDone;
    public float PointsEarned;

    public void AddBattle(GameStats battle)
    {
        EnemyKills += battle.EnemyKills;
        BattleTime += battle.BattleTime;
        DamageDealt += battle.DamageDealt;
        DamageReceived += battle.DamageReceived;
        HealingDone += battle.HealingDone;
        PointsEarned += battle.PointsEarned;
    }

    public void ResetBattle(int requiredKills)
    {
        EnemyKills = 0;
        KillsRequired = requiredKills;
        BattleTime = 0;
        DamageDealt = 0;
        DamageReceived = 0;
        HealingDone = 0;
        PointsEarned = 0;
    }
}
