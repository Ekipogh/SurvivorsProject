using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class ShipBuilder : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private GameObject baseBlockPrefab;
    [SerializeField] private GameObject baseBlockPreviewPrefab;
    [SerializeField] private BuildManager buildManager;
    [SerializeField] private Weapon initialWeaponPrefab;

    private bool _isBuildingMode;
    private ShopItemOption _pendingItem;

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
        if (_isBuildingMode && _pendingItem != null)
        {
            UpdatePreview();
            if (Input.GetMouseButtonDown(0)) // Left mouse button
            {
                Vector2Int gridPosition = GetGridPositionFromMouse();
                if (_pendingItem.ItemType == ShopItemType.Weapon)
                    TryPlacePurchasedWeapon(gridPosition);
                else
                    TryPlacePurchasedBlock(gridPosition);
                return;
            }
            if (Input.GetMouseButtonDown(1)) // Right mouse button
            {
                buildManager.CancelCurrentPurchase();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                buildManager.CancelCurrentPurchase();
                return;
            }
        }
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

    private void UpdatePreview()
    {
        Vector2Int gridPosition = GetGridPositionFromMouse();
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
        foreach (Vector2Int direction in new Vector2Int[] { Vector2Int.up,
                                                            Vector2Int.down,
                                                            Vector2Int.left,
                                                            Vector2Int.right })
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
