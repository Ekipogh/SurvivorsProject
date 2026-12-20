using System.Collections.Generic;
using UnityEngine;

public class RocketProjectile : BattleProjectile
{
    [SerializeField] private GameObject ExplosionEffect;

    private Enemy _target;
    private float _turnSpeed;
    private float _explosionRadius;

    public void Launch(WeaponStats stats, Enemy target)
    {
        Initialize(stats, 2f * stats.Range);
        _target = target;
        _turnSpeed = stats.RotationSpeed;
        _explosionRadius = stats.AoeRadius;
    }

    protected override float Steer(float heading, Vector2 position)
    {
        if (_target == null || _target.IsDead())
            return heading;

        Vector2 direction = (Vector2)_target.transform.position - position;
        if (direction.sqrMagnitude < 0.0001f)
            return heading;

        float desiredHeading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        return Mathf.MoveTowardsAngle(heading, desiredHeading, _turnSpeed * Time.fixedDeltaTime);
    }

    protected override void OnHit(Enemy enemy)
    {
        var victims = new HashSet<Enemy> { enemy };
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(transform.position, _explosionRadius, LayerMask.GetMask("Enemy")))
        {
            Enemy victim = collider.GetComponentInParent<Enemy>();
            if (victim != null && !victim.IsDead())
                victims.Add(victim);
        }

        // Create the effect first so a stage transition triggered by damage can remove it.
        if (ExplosionEffect != null)
            Instantiate(ExplosionEffect, transform.position, Quaternion.identity, transform.parent);

        foreach (Enemy victim in victims)
        {
            if (victim != null && !victim.IsDead())
                victim.ChangeHealth(-Damage);
        }
    }
}
