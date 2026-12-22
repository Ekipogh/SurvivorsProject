using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class EnemyController : MonoBehaviour
{
    public Player Player;
    public Enemy EnemyPrefab;

    public GameObject MapGrid;
    public int SpawnInterval = 2; // Time interval between spawns in seconds
    public int MaxEnemies = 5; // Maximum number of enemies allowed in the scene
    [SerializeField] private int _requiredKillCount = 10; // Required kill count to end the battle stage

    [SerializeField] private float SpawnRadiusMinimum = 10f;
    [SerializeField] private float SpawnRadiusMaximum = 15f; // Radius around the player to spawn enemies
    private int _enemyId = 0; // Unique ID for each enemy
    private const float ZPosition = -1f; // Fixed Z position for spawning enemies
    private const int MaxSpawnAttempts = 20;

    private List<Enemy> _enemies = new List<Enemy>(); // List to keep track of spawned enemies

    private Tilemap _groundMap;
    private Tilemap _wallMap;
    private Tilemap _objectsMap;
    private Bounds _spawnBounds;

    Coroutine _spawnCoroutine;

    private int _completedBattleCount = 0;

    public int GetCompletedBattleCount() => _completedBattleCount;

    [SerializeField] private Transform pickupsParent;
    internal Transform PickupsParent => pickupsParent;

    [SerializeField] private BattleSpawnSchedule spawnSchedule;
    [SerializeField] private GameStats gameStats;
    internal GameStats BattleStats { get; private set; }
    private int _activeCap;
    private float _activeInterval;
    private float _activeMinimumRadius;
    private float _activeMaximumRadius;

    private void OnDestroy()
    {
        if (BattleStats != null)
            Destroy(BattleStats);
    }

    internal bool HasPendingPickups
    {
        get
        {
            if (!pickupsParent)
                return false;

            foreach (Transform child in pickupsParent)
            {
                if (child.gameObject.activeSelf)
                    return true;
            }
            return false;
        }
    }

    void Awake()
    {
        BattleStats = gameStats != null ? Instantiate(gameStats) : ScriptableObject.CreateInstance<GameStats>();
        CacheTilemaps();

        if (_groundMap == null)
        {
            Debug.LogError("EnemyController could not find GroundMap under the assigned MapGrid.");
            enabled = false;
            return;
        }

        _spawnBounds = GetTilemapWorldBounds(_groundMap);

        if (!pickupsParent)
        {
            pickupsParent = new GameObject("Battle Pickups").transform;
            pickupsParent.SetParent(transform, false);
        }
    }

    private void CacheTilemaps()
    {
        if (MapGrid == null)
        {
            Debug.LogError("EnemyController requires a MapGrid reference.");
            return;
        }

        Tilemap[] tilemaps = MapGrid.GetComponentsInChildren<Tilemap>();
        foreach (Tilemap tilemap in tilemaps)
        {
            switch (tilemap.gameObject.name)
            {
                case "GroundMap":
                    _groundMap = tilemap;
                    break;
                case "WallMap":
                    _wallMap = tilemap;
                    break;
                case "ObjectsMap":
                    _objectsMap = tilemap;
                    break;
            }
        }

        if (_groundMap == null && tilemaps.Length > 0)
        {
            _groundMap = tilemaps[0];
        }
    }

    private Bounds GetTilemapWorldBounds(Tilemap tilemap)
    {
        BoundsInt cellBounds = tilemap.cellBounds;
        Vector3 min = tilemap.CellToWorld(cellBounds.min);
        Vector3 max = tilemap.CellToWorld(cellBounds.max);
        Vector3 center = (min + max) * 0.5f;
        Vector3 size = max - min;

        center.z = ZPosition;
        size.z = 0f;

        return new Bounds(center, size);
    }

    private IEnumerator SpawnEnemies()
    {
        while (BattleStats.EnemyKills < BattleStats.KillsRequired)
        {
            if (_enemies.Count >= _activeCap)
            {
                yield return null; // Wait for the next frame and check again
                continue;
            }
            SpawnEnemy();
            // Wait for the specified spawn interval before spawning the next enemy
            yield return new WaitForSeconds(_activeInterval);
        }
    }

    private void SpawnEnemy()
    {
        _enemyId++;
        if (!TryGetSpawnPosition(out Vector3 spawnPosition))
        {
            Debug.LogWarning("EnemyController could not find a valid spawn position.");
            _enemyId--;
            return;
        }

        // Instantiate the enemy prefab at the spawn position with no rotation
        Enemy newEnemy = Instantiate(EnemyPrefab, spawnPosition, Quaternion.identity);
        // Set the enemy layer to "Enemy" for proper collision and interaction
        newEnemy.gameObject.layer = LayerMask.NameToLayer("Enemy");

        // Set the enemy's target to the player
        newEnemy.Player = Player;

        // Set the enemy's tag to "Enemy" for identification
        newEnemy.gameObject.tag = "Enemy";
        // Set the enemy's name to "Enemy" for identification
        newEnemy.gameObject.name = $"Enemy {_enemyId}";
        newEnemy.EnemyController = this; // Set the EnemyController reference in the Enemy script

        _enemies.Add(newEnemy); // Add the new enemy to the list
    }

    private bool TryGetSpawnPosition(out Vector3 spawnPosition)
    {
        Vector2 playerPosition = Player.transform.position;
        float minRadiusSqr = _activeMinimumRadius * _activeMinimumRadius;
        float maxRadiusSqr = _activeMaximumRadius * _activeMaximumRadius;

        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            if (randomDirection == Vector2.zero)
            {
                randomDirection = Vector2.right;
            }
            float randomRange = Mathf.Sqrt(Random.Range(minRadiusSqr, maxRadiusSqr));
            Vector3 candidate = playerPosition + randomDirection * randomRange;
            candidate = ClampToSpawnBounds(candidate);

            if (!IsSpawnCellWalkable(candidate, out Vector3 snappedSpawnPosition))
            {
                continue;
            }

            float snappedDistanceSqr = ((Vector2)snappedSpawnPosition - playerPosition).sqrMagnitude;
            if (snappedDistanceSqr < minRadiusSqr || snappedDistanceSqr > maxRadiusSqr)
            {
                continue;
            }

            spawnPosition = snappedSpawnPosition;
            return true;
        }

        spawnPosition = Vector3.zero;
        return false;
    }

    private Vector3 ClampToSpawnBounds(Vector3 position)
    {
        Vector3 min = _spawnBounds.min;
        Vector3 max = _spawnBounds.max;

        position.x = Mathf.Clamp(position.x, min.x, max.x);
        position.y = Mathf.Clamp(position.y, min.y, max.y);
        position.z = ZPosition;

        return position;
    }

    private bool IsSpawnCellWalkable(Vector3 position, out Vector3 snappedSpawnPosition)
    {
        Vector3Int cellPosition = _groundMap.WorldToCell(position);
        if (!_groundMap.HasTile(cellPosition))
        {
            snappedSpawnPosition = Vector3.zero;
            return false;
        }

        if (_wallMap != null && _wallMap.HasTile(cellPosition))
        {
            snappedSpawnPosition = Vector3.zero;
            return false;
        }

        if (_objectsMap != null && _objectsMap.HasTile(cellPosition))
        {
            snappedSpawnPosition = Vector3.zero;
            return false;
        }

        snappedSpawnPosition = _groundMap.GetCellCenterWorld(cellPosition);
        snappedSpawnPosition.z = ZPosition;
        return true;
    }

    void Update()
    {
        GameStageManager stageManager = GameStageManager.Instance;
        if (!stageManager || stageManager.CurrentGameStage != GameStage.Battle)
            return;

        // clear dead enemies from the list
        List<Enemy> deadEnemies = new();
        foreach (Enemy enemy in _enemies)
        {
            if (enemy.IsDead())
            {
                deadEnemies.Add(enemy);
            }
        }
        foreach (Enemy deadEnemy in deadEnemies)
        {
            _enemies.Remove(deadEnemy);
            Destroy(deadEnemy.gameObject); // Destroy the enemy game object
        }
        // update player's enemies list
        Player.UpdateEnemyList(_enemies);
    }

    public void IncrementKillCount()
    {
        GameStageManager stageManager = GameStageManager.Instance;
        if (stageManager == null || stageManager.CurrentGameStage != GameStage.Battle)
            return;

        BattleStats.EnemyKills++;
        if (BattleStats.EnemyKills >= BattleStats.KillsRequired)
        {
            _completedBattleCount++;
            stageManager.SetGameStage(GameStage.PostBattle);
        }
        else
        {
            stageManager.RefreshKillProgress();
        }
    }

    public void StartBattleStage()
    {
        BattleSpawnSchedule.BattleSettings settings = spawnSchedule != null
            ? spawnSchedule.GetSettings(_completedBattleCount)
            : null;
        _activeCap = Mathf.Max(1, settings?.MaxEnemies ?? MaxEnemies);
        _activeInterval = Mathf.Max(0.01f, settings?.SpawnInterval ?? SpawnInterval);
        _activeMinimumRadius = Mathf.Max(0f, settings?.MinimumRadius ?? SpawnRadiusMinimum);
        _activeMaximumRadius = Mathf.Max(_activeMinimumRadius, settings?.MaximumRadius ?? SpawnRadiusMaximum);
        BattleStats.ResetBattle(Mathf.Max(1, settings?.RequiredKills ?? _requiredKillCount));
        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine); // Stop any existing spawn coroutine
        }
        _spawnCoroutine = StartCoroutine(SpawnEnemies());
    }

    public void StopBattleStage()
    {
        if (_spawnCoroutine != null)
        {
            StopCoroutine(_spawnCoroutine); // Stop the spawn coroutine
            _spawnCoroutine = null;
        }
        // clear the rest of the enemies in the scene
        foreach (Enemy enemy in _enemies)
        {
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }
        _enemies.Clear(); // Clear the list of enemies
        Player.UpdateEnemyList(_enemies);
    }

    internal void ClearPickups()
    {
        if (!pickupsParent)
            return;

        foreach (Transform child in pickupsParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
}
