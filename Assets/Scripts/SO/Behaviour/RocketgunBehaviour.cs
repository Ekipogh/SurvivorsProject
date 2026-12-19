using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Weapons/Rocketgun")]
public class RocketgunBehaviour : WeaponBehaviour
{
    public GameObject RocketPrefab;

    public override void Shoot(Weapon weapon)
    {
        if (RocketPrefab == null || !RocketPrefab.TryGetComponent(out RocketProjectile rocketPrefab))
            return;

        RocketProjectile rocket = Instantiate(rocketPrefab, weapon.ProjectileSpawnPosition,
            weapon.ProjectileSpawnRotation, GameStageManager.Instance.BattleEffects);
        rocket.Launch(weapon.Stats, weapon.TargetEnemy);
    }
}
