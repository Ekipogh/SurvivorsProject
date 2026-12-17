using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Weapons/Cannon")]
public class CannonBehaviour : WeaponBehaviour
{
    public GameObject BulletPrefab;

    public override void Shoot(Weapon weapon)
    {
        if (BulletPrefab == null || !BulletPrefab.TryGetComponent(out CannonRound roundPrefab))
            return;

        CannonRound round = Instantiate(roundPrefab, weapon.ProjectileSpawnPosition,
            weapon.ProjectileSpawnRotation, GameStageManager.Instance.BattleEffects);
        round.Launch(weapon.Stats);
    }
}
