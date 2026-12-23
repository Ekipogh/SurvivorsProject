using UnityEngine;

[CreateAssetMenu(fileName = "GameStats", menuName = "Scriptable Objects/GameStats")]
public class GameStats : ScriptableObject
{
    public int GameLevel;
    public int EnemyKills;
    public int KillsRequired;
    public float BattleTime;
    public float DamageDealt;
    public float DamageReceived;
    public float HealingDone;
    public float PointsEarned;

    public void AddBattle(GameStats battle)
    {
        GameLevel = battle.GameLevel;
        EnemyKills += battle.EnemyKills;
        BattleTime += battle.BattleTime;
        DamageDealt += battle.DamageDealt;
        DamageReceived += battle.DamageReceived;
        HealingDone += battle.HealingDone;
        PointsEarned += battle.PointsEarned;
    }

    public void ResetBattle(int gameLevel, int requiredKills)
    {
        GameLevel = gameLevel;
        EnemyKills = 0;
        KillsRequired = requiredKills;
        BattleTime = 0;
        DamageDealt = 0;
        DamageReceived = 0;
        HealingDone = 0;
        PointsEarned = 0;
    }
}
