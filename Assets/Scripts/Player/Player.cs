using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;

public class Player : GameCharacter
{
    private Rigidbody2D _rb;

    private readonly Dictionary<string, float> _speedBonuses = new();
    private readonly Dictionary<string, float> _speedMultipliers = new();
    private readonly Dictionary<string, (TemporaryBonusPickupDefinition Definition, double ExpiresAt)> _temporaryBonuses = new();
    private readonly List<string> _expiredTemporaryBonusKeys = new();

    private Vector2 _currentVelocity;
    private Vector2 _lookDirection;
    private Vector2 _moveInput;
    private float _rotationInput;
    private bool _hasLookDirection;

    public PlayerStats PlayerStatsData;

    [SerializeField] private Transform blocksParent;
    [SerializeField, Min(0f)] private float lootAttractionRadius = 1.5f;

    public float LootAttractionRadius => lootAttractionRadius;

    public void SetLootAttractionRadius(float radius)
    {
        lootAttractionRadius = Mathf.Max(0f, radius);
        foreach (Transform child in blocksParent)
        {
            if (child.TryGetComponent(out ShipBlock block))
            {
                block.SetLootAttractionRadius(lootAttractionRadius);
            }
        }
    }

    internal List<Enemy> CurrentEnemies { get; private set; } = new();

    public Rigidbody2D Rb
    {
        get
        {
            if (_rb == null)
            {
                _rb = GetComponent<Rigidbody2D>();
            }
            return _rb;
        }
    }


    protected override void Awake()
    {
        _currentVelocity = Vector2.zero;
        _lookDirection = Vector2.zero;
        _moveInput = Vector2.zero;
        _rotationInput = 0f;
        _hasLookDirection = false;
        base.Awake();

        // reset points to 0 at the start of the game
        if (PlayerStatsData != null)
        {
            PlayerStatsData.CurrentPoints = 0f;
        }
    }

    public void Move(Vector2 direction)
    {
        _moveInput = direction;
    }

    public void LookTowards(Vector2 direction)
    {
        _hasLookDirection = direction.sqrMagnitude > Stats.LookInputDeadzone * Stats.LookInputDeadzone;
        _lookDirection = _hasLookDirection ? direction.normalized : Vector2.zero;
    }

    public void Rotate(float direction)
    {
        _rotationInput = Mathf.Clamp(direction, -1f, 1f);
        if (!Mathf.Approximately(_rotationInput, 0f))
            _hasLookDirection = false;
    }

    void FixedUpdate()
    {
        ExpireTemporaryBonuses();
        MovePlayer();
        RotatePlayer();
    }

    private void OnDisable()
    {
        ClearTemporaryBonuses();
    }

    internal bool TryApplyTemporaryBonus(TemporaryBonusPickupDefinition definition)
    {
        GameStageManager stageManager = GameStageManager.Instance;
        if (!stageManager || !stageManager.CanCollectLoot || !definition.CanApply(this))
        {
            return false;
        }

        definition.ApplyModifier(this);
        _temporaryBonuses[definition.BonusKey] = (definition, Time.timeAsDouble + definition.Duration);
        return true;
    }

    private void ExpireTemporaryBonuses()
    {
        double now = Time.timeAsDouble;
        foreach (var bonus in _temporaryBonuses)
        {
            if (now >= bonus.Value.ExpiresAt)
            {
                bonus.Value.Definition.RemoveModifier(this);
                _expiredTemporaryBonusKeys.Add(bonus.Key);
            }
        }

        foreach (string key in _expiredTemporaryBonusKeys)
        {
            _temporaryBonuses.Remove(key);
        }
        _expiredTemporaryBonusKeys.Clear();
    }

    internal void ClearTemporaryBonuses()
    {
        foreach (var bonus in _temporaryBonuses.Values)
        {
            bonus.Definition.RemoveModifier(this);
        }
        _temporaryBonuses.Clear();
    }

    private void MovePlayer()
    {
        Vector2 desiredInput = _moveInput;
        if (desiredInput.sqrMagnitude <= Stats.MoveInputDeadzone * Stats.MoveInputDeadzone)
        {
            desiredInput = Vector2.zero;
        }
        else if (desiredInput.sqrMagnitude > 1f)
        {
            desiredInput.Normalize();
        }

        float modifiedSpeed = GetModifiedSpeed();
        Vector2 targetVelocity = desiredInput * modifiedSpeed;
        float acceleration = desiredInput == Vector2.zero ? Stats.Deceleration : Stats.Acceleration;
        _currentVelocity = Vector2.MoveTowards(_currentVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);

        if (_currentVelocity.sqrMagnitude <= 0.0001f)
        {
            _currentVelocity = Vector2.zero;
        }

        Rb.MovePosition(Rb.position + _currentVelocity * Time.fixedDeltaTime);
    }

    private void RotatePlayer()
    {
        if (!Mathf.Approximately(_rotationInput, 0f))
        {
            float nextAngle = Rb.rotation - _rotationInput * Stats.RotationSpeed * Time.fixedDeltaTime;
            Rb.MoveRotation(nextAngle);
            return;
        }

        if (_hasLookDirection)
        {
            float angle = Mathf.Atan2(_lookDirection.y, _lookDirection.x) * Mathf.Rad2Deg - 90f;
            float nextAngle = Mathf.MoveTowardsAngle(Rb.rotation, angle, Stats.RotationSpeed * Time.fixedDeltaTime);
            Rb.MoveRotation(nextAngle);
        }
    }

    public void SetSpeedMultiplier(string sourceId, float multiplier)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        _speedMultipliers[sourceId] = Mathf.Max(0f, multiplier);
    }

    public void RemoveSpeedMultiplier(string sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        _speedMultipliers.Remove(sourceId);
    }

    public void SetSpeedBonus(string sourceId, float bonus)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        _speedBonuses[sourceId] = bonus;
    }

    public void RemoveSpeedBonus(string sourceId)
    {
        if (string.IsNullOrWhiteSpace(sourceId))
        {
            return;
        }

        _speedBonuses.Remove(sourceId);
    }

    public Vector2 CurrentVelocity => _currentVelocity;

    public float CurrentMoveSpeed => GetModifiedSpeed();

    protected override void Die()
    {
        GameStageManager.Instance.SetGameStage(GameStage.GameOver);
    }

    public void UpdateEnemyList(List<Enemy> enemyList)
    {
        CurrentEnemies = enemyList;
        foreach (Transform child in blocksParent)
        {
            if (child.TryGetComponent(out ShipBlock block))
            {
                block.UpdateWeapon(enemyList);
            }
        }
    }

    private float GetModifiedSpeed()
    {
        float speed = Mathf.Max(0f, Stats.Speed);

        foreach (float bonus in _speedBonuses.Values)
        {
            speed += bonus;
        }

        foreach (float multiplier in _speedMultipliers.Values)
        {
            speed *= Mathf.Max(0f, multiplier);
        }

        return Mathf.Max(0f, speed);
    }

    public void RewardPoints(float points)
    {
        PlayerStatsData.CurrentPoints += points;
    }

    public bool TrySpendPoints(float points)
    {
        if (PlayerStatsData == null)
        {
            Debug.LogWarning("Cannot spend points because PlayerStatsData is not assigned.");
            return false;
        }

        if (PlayerStatsData.CurrentPoints < points)
        {
            return false;
        }

        PlayerStatsData.CurrentPoints -= points;
        return true;
    }

    public void SetControlEnabled(bool enabled)
    {
        this.enabled = enabled;
        Rb.simulated = enabled;
    }

    public bool CanAfford(float cost)
    {
        if (PlayerStatsData == null)
        {
            Debug.LogWarning("Cannot check affordability because PlayerStatsData is not assigned.");
            return false;
        }

        return PlayerStatsData.CurrentPoints >= cost;
    }
}
