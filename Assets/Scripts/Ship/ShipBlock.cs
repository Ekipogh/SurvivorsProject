using System.Collections.Generic;
using UnityEngine;

public class ShipBlock : MonoBehaviour
{
    [SerializeField] private float hpBonus = 25f;
    [SerializeField] private Transform weaponMountPoint;
    [SerializeField] private CircleCollider2D lootAttractionTrigger;

    public Vector2Int GridPosition { get; private set; }
    public float HPBonus => hpBonus;
    public Transform WeaponMountPoint => weaponMountPoint;
    public Weapon MountedWeapon { get; private set; }
    internal Player Owner { get; private set; }
    internal CircleCollider2D LootAttractionTrigger => lootAttractionTrigger;

    public void Initialize(Vector2Int gridPosition, Player owner)
    {
        GridPosition = gridPosition;
        Owner = owner;
        SetLootAttractionRadius(owner.LootAttractionRadius);
        name = $"ShipBlock_{gridPosition.x}_{gridPosition.y}";
    }

    internal void SetLootAttractionRadius(float radius)
    {
        lootAttractionTrigger.radius = radius;
        lootAttractionTrigger.enabled = radius > 0f;
    }

    public bool HasWeaponMounted => MountedWeapon != null;

    public bool TryMountWeapon(Weapon weapon, List<Enemy> enemies)
    {
        if (weapon == null || weaponMountPoint == null || HasWeaponMounted)
            return false;

        MountedWeapon = weapon;
        weapon.EnemyList = enemies;
        weapon.transform.SetParent(weaponMountPoint, false);
        weapon.transform.localPosition = Vector3.zero;
        return true;
    }

    public Vector3 MountPosition() => weaponMountPoint.position;

    public void UpdateWeapon(List<Enemy> enemies)
    {
        if (HasWeaponMounted)
        {
            MountedWeapon.EnemyList = enemies;
        }
    }
}
