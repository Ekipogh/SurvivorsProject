using System;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : GameCharacter
{
    public Player Player;

    public EnemyStats EnemyStatsData;

    // States
    private bool _isDamagingPlayer = false;
    private bool _isDead = false;
    private readonly HashSet<Collider2D> _playerHullContacts = new();

    private float _damageCooldown = 1f; // damage cooldown time in seconds
    private float _damageTimer = 2f; // timer to track damage cooldown, start able to damage player

    public Vector3 Rotation;

    public Transform Sprite;

    public EnemyController EnemyController { get; set; }

    public List<LootTableEntry> LootTable = new();

    private const float _lootDropDistance = 0.5f;

    void Update()
    {
        // Move towards the player
        if (Player != null && !_isDamagingPlayer)
        {
            Vector2 direction = (Player.transform.position - transform.position).normalized;
            transform.position += Stats.Speed * Time.deltaTime * (Vector3)direction;
            // rotate towards the player
            Vector3 targetDirection = Player.transform.position - transform.position;
            float angle = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg - 90f;
            Quaternion rotation = Quaternion.Euler(new Vector3(0, 0, angle));
            Sprite.transform.rotation = Quaternion.RotateTowards(Sprite.transform.rotation, rotation, Stats.RotationSpeed * Time.deltaTime);
        }
        DamagePlayer();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerHullContacts.Add(other);
            _isDamagingPlayer = _playerHullContacts.Count > 0;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _playerHullContacts.Remove(other);
            _isDamagingPlayer = _playerHullContacts.Count > 0;
        }
    }

    private void OnDisable()
    {
        _playerHullContacts.Clear();
        _isDamagingPlayer = false;
    }

    protected override void Die()
    {
        if (_isDead) return; // Prevent multiple death triggers
        _isDead = true;
        EnemyController?.IncrementKillCount(); // Notify the EnemyController that this enemy has been killed
        DropLoot();
    }

    private void DamagePlayer()
    {
        if (_isDamagingPlayer && Player != null)
        {
            // Check if the damage cooldown has elapsed
            _damageTimer += Time.deltaTime;
            if (_damageTimer >= _damageCooldown)
            {
                // Deal damage to the player
                Player.ChangeHealth(-EnemyStatsData.Damage);
                _damageTimer = 0f; // Reset the damage timer
            }
        }
    }

    internal bool IsDead()
    {
        return _isDead;
    }

    private void DropLoot()
    {
        foreach (LootTableEntry entry in LootTable)
        {
            float rolledChance = UnityEngine.Random.value;
            float entryChance = entry.Chance;
            if (rolledChance <= entryChance)
            {
                PickUp lootPrefab = entry.DropPrefab;
                PickupDefinition pickupDefinition = entry.PickupDefinition;
                Vector3 dropLocation = transform.position + (Vector3)UnityEngine.Random.insideUnitCircle * _lootDropDistance;
                PickUp loot = Instantiate(lootPrefab, dropLocation, Quaternion.identity, EnemyController?.PickupsParent);
                loot.PickupDefinition = pickupDefinition;
            }
        }
    }
}
