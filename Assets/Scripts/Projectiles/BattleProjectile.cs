using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class BattleProjectile : MonoBehaviour
{
    private Rigidbody2D _body;
    private Vector2 _lastPosition;
    private float _remainingDistance;
    private float _speed;
    private bool _spent;

    protected float Damage { get; private set; }

    protected void Initialize(WeaponStats stats, float travelDistance)
    {
        _body = GetComponent<Rigidbody2D>();
        _lastPosition = _body.position;
        _remainingDistance = travelDistance;
        _speed = stats.ProjectileSpeed;
        Damage = stats.DamageModifier;
    }

    protected virtual float Steer(float heading, Vector2 position) => heading;

    protected void FixedUpdate()
    {
        if (_spent || _body == null)
            return;

        Vector2 position = _body.position;
        _remainingDistance -= Vector2.Distance(position, _lastPosition);
        _lastPosition = position;
        if (_remainingDistance <= 0.0001f || _speed <= 0f)
        {
            _spent = true;
            Destroy(gameObject);
            return;
        }

        float heading = Steer(_body.rotation, position);
        _body.MoveRotation(heading);
        Vector2 direction = Quaternion.Euler(0f, 0f, heading) * Vector2.up;
        _body.linearVelocity = direction * Mathf.Min(_speed, _remainingDistance / Time.fixedDeltaTime);
    }

    protected void OnTriggerEnter2D(Collider2D collision)
    {
        if (_spent || !gameObject.activeInHierarchy)
            return;

        Enemy enemy = collision.GetComponentInParent<Enemy>();
        if (enemy == null || enemy.IsDead())
            return;

        _spent = true;
        OnHit(enemy);
        Destroy(gameObject);
    }

    protected abstract void OnHit(Enemy enemy);
}
