using UnityEngine;

public class BuildManager : MonoBehaviour
{
    [SerializeField] private ShopController shopController;
    [SerializeField] private Transform gameUI;
    [SerializeField] private ShipBuilder shipBuilder;
    [SerializeField] private Player player;
    [SerializeField] private GameStageManager gameStageManager;
    [SerializeField] private EnemyController enemyController;

    public void EnableBuildingMode(bool enable)
    {
        if (enable) shopController.OnBuildStageEntered(enemyController.GetCompletedBattleCount());
        shopController.MakeShopUIVisible(enable);

        gameUI.gameObject.SetActive(!enable);
        player.SetControlEnabled(!enable);
        if (enable)
        {
            shipBuilder.BeginBuildMode();
        }
        else
        {
            shipBuilder.EndBuildMode();
        }
    }

    public void PurchaseShopItem(ShopItemOption itemOption)
    {
        if (itemOption == null || !itemOption.IsPurchasable)
        {
            return;
        }
        if (player == null || !player.CanAfford(itemOption.Cost))
        {
            Debug.Log("Not enough points to purchase the item.");
            return;
        }

        switch (itemOption.ItemType)
        {
            case ShopItemType.Weapon:
                if (!player.TrySpendPoints(itemOption.Cost))
                {
                    Debug.Log("Not enough points to purchase the weapon.");
                    return;
                }
                Debug.Log($"Purchasing weapon stub: {itemOption.DisplayName} (ID {itemOption.CatalogId}, Lv {itemOption.WeaponLevel})");
                OnBlockPlaced();  // Borrowing end block placement logic to mock weapon purchase
                break;
            case ShopItemType.ShipBlock:
                shopController.MakeShopUIVisible(false);
                Debug.Log("Purchasing Ship Block");
                shipBuilder.BeginPlacingBlock(itemOption.Cost);
                break;
            case ShopItemType.Upgrade:
                // Implement upgrade purchase logic
                Debug.Log("Purchasing Upgrade");
                break;
            default:
                Debug.LogWarning("Unknown shop item type.");
                break;
        }
    }

    public void OnBlockPlaced()
    {
        gameStageManager.SetGameStage(GameStage.Battle);
    }

    public void CancelCurrentPurchase()
    {
        shipBuilder.CancelCurrentPlacement();
        shopController.MakeShopUIVisible(true);
    }
}
