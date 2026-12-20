public class CannonRound : BattleProjectile
{
    public void Launch(WeaponStats stats) => Initialize(stats, stats.Range);

    protected override void OnHit(Enemy enemy) => enemy.ChangeHealth(-Damage);
}
