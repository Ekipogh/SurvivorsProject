using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Weapons/Laser Gun")]
public class LaserGunBehaviour : WeaponBehaviour
{
    // The visible beam occupies only the center few pixels of the sprite.
    private const float BeamSpriteWidth = 0.64f;
    private const float BeamDuration = 0.2f;

    [SerializeField] private Sprite laserSprite;
    [SerializeField] private Material laserMaterial;

    public override void Shoot(Weapon weapon)
    {
        Vector3 origin = weapon.ProjectileSpawnPosition;
        Vector2 direction = weapon.AimDirection;
        float range = weapon.Stats.Range;
        int penetrationLimit = weapon.Stats.MaxPenetrations;
        Vector3 endpoint = origin + (Vector3)(direction * range);

        var filter = new ContactFilter2D();
        filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        var hits = new List<RaycastHit2D>();
        Physics2D.Raycast(origin, direction, filter, hits, range);

        var victims = new HashSet<Enemy>();
        foreach (RaycastHit2D hit in hits)
        {
            if (penetrationLimit == 0)
                break;

            Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy == null || enemy.IsDead() || !victims.Add(enemy))
                continue;

            if (victims.Count == penetrationLimit)
            {
                endpoint = new Vector3(hit.point.x, hit.point.y, origin.z);
                break;
            }
        }

        SpriteRenderer beam = DrawBeam(weapon, origin, endpoint, "Laser Beam", laserSprite,
            laserMaterial, BeamSpriteWidth, BeamDuration);
        if (beam != null)
            weapon.StartCoroutine(FadeBeam(beam));

        foreach (Enemy enemy in victims)
            enemy.ChangeHealth(-weapon.Stats.DamageModifier);
    }

    private static IEnumerator FadeBeam(SpriteRenderer beam)
    {
        Color color = beam.color;
        float elapsed = 0f;
        while (beam != null && beam.gameObject.activeInHierarchy && elapsed < BeamDuration)
        {
            color.a = 1f - elapsed / BeamDuration;
            beam.color = color;
            yield return null;
            elapsed += Time.deltaTime;
        }
    }
}
