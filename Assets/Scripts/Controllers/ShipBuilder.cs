using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

public class ShipBuilder : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private GameObject baseBlockPrefab;
    [SerializeField] private GameObject baseBlockPreviewPrefab;
    [SerializeField] private BuildManager buildManager;
    [SerializeField] private Weapon initialWeaponPrefab;

    private bool _isBuildingMode;
    private ShopItemOption _pendingItem;
    private bool _usingGamepad;
    private int _placementStartFrame;
    private Vector3 _lastMousePosition;
    private Vector2Int _placementPosition;
    private Vector2Int _heldDirection;
    private float _nextMoveTime;
    private static readonly Vector2Int[] GridDirections =
        { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    private readonly Dictionary<Vector2Int, ShipBlock> shipBlocks = new();

    private GameObject _currentPreviewBlock;
    private SpriteRenderer _weaponPreview;

    private Transform playerBlocksParent;

    void Start()
    {
        playerBlocksParent = player.transform.Find("Blocks");
        InitShip();
        InitPreviewBlock();
    }

    void Update()
    {
        if (!_isBuildingMode || _pendingItem == null || Time.frameCount == _placementStartFrame)
            return;

        Gamepad gamepad = Gamepad.current;
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) ||
            gamepad?.buttonEast.wasPressedThisFrame == true)
        {
            buildManager.CancelCurrentPurchase();
            return;
        }

        bool mouseConfirm = Input.GetMouseButtonDown(0);
        bool gamepadConfirm = gamepad?.buttonSouth.wasPressedThisFrame == true;
        Vector3 mousePosition = Input.mousePosition;
        if (mouseConfirm || mousePosition != _lastMousePosition)
            _usingGamepad = false;
        _lastMousePosition = mousePosition;

        Vector2 direction = gamepad?.dpad.ReadValue() ?? Vector2.zero;
        if (direction == Vector2.zero && gamepad != null)
            direction = gamepad.leftStick.ReadValue();

        if (!mouseConfirm)
            UpdateGamepadPosition(direction, gamepadConfirm);

        Vector2Int gridPosition = _usingGamepad ? _placementPosition : GetGridPositionFromMouse();
        UpdatePreview(gridPosition);

        if (!mouseConfirm && !gamepadConfirm)
            return;

        if (_pendingItem.ItemType == ShopItemType.Weapon)
            TryPlacePurchasedWeapon(gridPosition);
        else
            TryPlacePurchasedBlock(gridPosition);
    }

    private void UpdateGamepadPosition(Vector2 input, bool confirm)
    {
        Vector2Int direction = Vector2Int.zero;
        if (input.sqrMagnitude >= 0.25f)
        {
            direction = Mathf.Abs(input.x) >= Mathf.Abs(input.y)
                ? new Vector2Int(input.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, input.y > 0 ? 1 : -1);
        }

        bool move = direction != Vector2Int.zero &&
            (direction != _heldDirection || (_usingGamepad && Time.unscaledTime >= _nextMoveTime));
        if (move)
            _nextMoveTime = Time.unscaledTime + (direction == _heldDirection ? 0.13f : 0.3f);
        _heldDirection = direction;

        if (!move && !confirm)
            return;

        _usingGamepad = true;
        if (move)
            _placementPosition = FindPlacementInDirection(direction);
    }

    private IEnumerable<Vector2Int> GetPlacementPositions()
    {
        if (_pendingItem.ItemType == ShopItemType.Weapon)
            return shipBlocks.Where(entry => HasEmptyMount(entry.Value)).Select(entry => entry.Key);

        if (shipBlocks.Count == 0)
            return new[] { Vector2Int.zero };

        return shipBlocks.Keys.SelectMany(cell => GridDirections.Select(direction => cell + direction))
            .Where(cell => !shipBlocks.ContainsKey(cell)).Distinct();
    }

    private Vector2Int FindPlacementInDirection(Vector2Int direction)
    {
        Vector2 localAxisX = player.transform.right;
        Vector2 localAxisY = player.transform.up;
        Vector2Int bestPosition = _placementPosition;
        float bestScore = float.PositiveInfinity;
        foreach (Vector2Int candidate in GetPlacementPositions())
        {
            Vector2Int offset = candidate - _placementPosition;
            Vector2 worldOffset = localAxisX * offset.x + localAxisY * offset.y;
            float forward = Vector2.Dot(worldOffset, direction);
            if (forward <= 0.001f)
                continue;

            float score = worldOffset.sqrMagnitude / forward;
            if (score < bestScore)
            {
                bestScore = score;
                bestPosition = candidate;
            }
        }

        return bestPosition;
    }

    public void InitShip()
    {
        if (shipBlocks.Count > 0)
        {
            Debug.LogWarning("Ship already initialized.");
            return;
        }
        ShipBlock block = CreateBlock(Vector2Int.zero, applyHealthBonus: false);
        // Add initial Cannon
        Weapon initialWeapon = Instantiate<Weapon>(initialWeaponPrefab);
        block.TryMountWeapon(initialWeapon, player.CurrentEnemies);
    }

    private void InitPreviewBlock()
    {
        if (_currentPreviewBlock == null)
        {
            _currentPreviewBlock = Instantiate(baseBlockPreviewPrefab, player.transform);
            _currentPreviewBlock.SetActive(false);
        }
    }

    private void TryPlacePurchasedBlock(Vector2Int gridPosition)
    {
        if (!IsValidPlacement(gridPosition))
        {
            Debug.LogWarning($"Invalid placement at {gridPosition}");
            return;
        }

        if (!player.TrySpendPoints(_pendingItem.Cost))
        {
            Debug.LogWarning($"Not enough points to place a ship block. Required: {_pendingItem.Cost}");
            buildManager.CancelCurrentPurchase();
            return;
        }

        CreateBlock(gridPosition, applyHealthBonus: true);
        CancelCurrentPlacement();
        buildManager.OnItemPlaced();
    }

    private void TryPlacePurchasedWeapon(Vector2Int gridPosition)
    {
        if (!shipBlocks.TryGetValue(gridPosition, out ShipBlock block) || !HasEmptyMount(block))
            return;

        float cost = _pendingItem.Cost;
        if (!player.TrySpendPoints(cost))
        {
            buildManager.CancelCurrentPurchase();
            return;
        }

        Weapon weapon = Instantiate(_pendingItem.WeaponPrefab);
        weapon.Player = player;
        if (!block.TryMountWeapon(weapon, player.CurrentEnemies))
        {
            Destroy(weapon.gameObject);
            player.RewardPoints(cost);
            return;
        }

        CancelCurrentPlacement();
        buildManager.OnItemPlaced();
    }

    private static bool HasEmptyMount(ShipBlock block) =>
        block != null && block.WeaponMountPoint != null && !block.HasWeaponMounted;

    private ShipBlock CreateBlock(Vector2Int gridPosition, bool applyHealthBonus)
    {
        GameObject newBlock = Instantiate(baseBlockPrefab, player.transform);
        newBlock.transform.localPosition = new Vector3(gridPosition.x, gridPosition.y, 0);
        newBlock.transform.parent = playerBlocksParent;
        ShipBlock shipBlockComponent = newBlock.GetComponent<ShipBlock>();
        shipBlockComponent.Initialize(gridPosition, player);
        shipBlocks.Add(gridPosition, shipBlockComponent);
        if (applyHealthBonus)
        {
            player.ApplyHealthBonus(shipBlockComponent.HPBonus);
        }

        return shipBlockComponent;
    }

    public void BeginBuildMode()
    {
        // Implement logic to begin build mode
        Debug.Log("Build mode started.");
        _isBuildingMode = true;
    }

    public void EndBuildMode()
    {
        // Implement logic to end build mode
        Debug.Log("Build mode ended.");
        _isBuildingMode = false;
        CancelCurrentPlacement();
    }

    public bool BeginPlacingItem(ShopItemOption item)
    {
        if (!_isBuildingMode)
        {
            Debug.LogWarning("Cannot place an item when not in build mode.");
            return false;
        }

        if (item.ItemType == ShopItemType.Weapon &&
            (item.WeaponPrefab == null || !shipBlocks.Values.Any(HasEmptyMount)))
        {
            Debug.Log("Weapon placement requires a weapon prefab and an empty mount.");
            return false;
        }

        CancelCurrentPlacement();
        _pendingItem = item;
        _placementStartFrame = Time.frameCount;
        _lastMousePosition = Input.mousePosition;
        _heldDirection = Vector2Int.zero;
        _usingGamepad = Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
        _placementPosition = GetPlacementPositions().OrderBy(cell => cell.sqrMagnitude).FirstOrDefault();
        if (item.ItemType == ShopItemType.Weapon)
            CreateWeaponPreview(item.WeaponPrefab);
        return true;
    }

    private void CreateWeaponPreview(Weapon prefab)
    {
        SpriteRenderer source = prefab.GetComponentInChildren<SpriteRenderer>();
        if (source == null)
            return;

        _weaponPreview = new GameObject("Weapon Placement Preview").AddComponent<SpriteRenderer>();
        _weaponPreview.sprite = source.sprite;
        _weaponPreview.sharedMaterial = source.sharedMaterial;
        _weaponPreview.sortingLayerID = source.sortingLayerID;
        _weaponPreview.sortingOrder = source.sortingOrder + 1;
        _weaponPreview.color = new Color(source.color.r, source.color.g, source.color.b, 0.5f);
        _weaponPreview.flipX = source.flipX;
        _weaponPreview.flipY = source.flipY;
        _weaponPreview.enabled = false;
        Transform root = prefab.transform;
        Transform preview = _weaponPreview.transform;
        preview.SetParent(player.transform, false);
        preview.SetLocalPositionAndRotation(root.InverseTransformPoint(source.transform.position),
            Quaternion.Inverse(root.rotation) * source.transform.rotation);
        preview.localScale = source.transform.lossyScale;
    }

    private void UpdatePreview(Vector2Int gridPosition)
    {
        if (_pendingItem.ItemType == ShopItemType.ShipBlock)
        {
            _currentPreviewBlock ??= Instantiate(baseBlockPreviewPrefab, player.transform);
            _currentPreviewBlock.SetActive(IsValidPlacement(gridPosition));
            _currentPreviewBlock.transform.localPosition = new Vector3(gridPosition.x, gridPosition.y, 0);
        }
        else if (_weaponPreview != null)
        {
            bool valid = shipBlocks.TryGetValue(gridPosition, out ShipBlock block) && HasEmptyMount(block);
            _weaponPreview.enabled = valid;
            if (valid && _weaponPreview.transform.parent != block.WeaponMountPoint)
                _weaponPreview.transform.SetParent(block.WeaponMountPoint, false);
        }
    }

    private Vector2Int GetGridPositionFromMouse()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogWarning("Main camera not found for grid position calculation.");
            return Vector2Int.zero;
        }

        Vector3 mouseScreenPosition = Input.mousePosition;

        // Project the cursor onto the player's Z plane so perspective cameras produce stable results.
        mouseScreenPosition.z = Mathf.Abs(mainCamera.transform.position.z - player.transform.position.z);
        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mouseScreenPosition);

        // Blocks are placed in player-local space, so convert world position to local before snapping.
        Vector3 mouseLocalPosition = player.transform.InverseTransformPoint(mouseWorldPosition);
        return new Vector2Int(Mathf.RoundToInt(mouseLocalPosition.x), Mathf.RoundToInt(mouseLocalPosition.y));
    }

    private bool IsValidPlacement(Vector2Int gridPosition)
    {
        // Check if the grid position is already occupied
        if (shipBlocks.ContainsKey(gridPosition))
        {
            return false;
        }

        if (shipBlocks.Count == 0)
        {
            return gridPosition == Vector2Int.zero;
        }

        // Check if the new block is adjacent to an existing block
        foreach (Vector2Int direction in GridDirections)
        {
            if (shipBlocks.ContainsKey(gridPosition + direction))
            {
                return true;
            }
        }

        return false;
    }

    public void CancelCurrentPlacement()
    {
        _pendingItem = null;
        _currentPreviewBlock?.SetActive(false);
        if (_weaponPreview != null)
        {
            _weaponPreview.enabled = false;
            Destroy(_weaponPreview.gameObject);
            _weaponPreview = null;
        }
    }

    public int FreeWeaponMountCount() => shipBlocks.Values.Count(HasEmptyMount);
}
