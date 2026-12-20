using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Weapons/Railgun")]
public class RailgunBehaviour : WeaponBehaviour
{
    // The visible beam occupies only the center few pixels of the sprite.
    private const float TracerSpriteWidth = 0.36f;
    private const float TracerDuration = 0.10f;

    [SerializeField] private Sprite tracerSprite;
    [SerializeField] private Material tracerMaterial;

    public override void Shoot(Weapon weapon)
    {
        Vector3 origin = weapon.ProjectileSpawnPosition;
        Vector2 direction = weapon.AimDirection;
        float range = weapon.Stats.Range;
        Enemy target = null;
        float distance = range;
        Vector3 endpoint = origin + (Vector3)(direction * range);

        var filter = new ContactFilter2D();
        filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        var hits = new List<RaycastHit2D>();
        Physics2D.Raycast(origin, direction, filter, hits, range);
        foreach (RaycastHit2D hit in hits)
        {
            Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy == null || enemy.IsDead() || (target != null && hit.distance >= distance))
                continue;

            distance = hit.distance;
            target = enemy;
            endpoint = new Vector3(hit.point.x, hit.point.y, origin.z);
        }

        DrawBeam(weapon, origin, endpoint, "Railgun Tracer", tracerSprite, tracerMaterial,
            TracerSpriteWidth, TracerDuration);
        if (target != null)
            target.ChangeHealth(-weapon.Stats.DamageModifier);
    }
}
