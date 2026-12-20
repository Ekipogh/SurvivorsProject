using System;
using UnityEngine;
using UnityEngine.UIElements;

public class BuildManager : MonoBehaviour
{
    [SerializeField] private ShopController shopController;
    [SerializeField] private Transform gameUI;
    [SerializeField] private ShipBuilder shipBuilder;
    [SerializeField] private Player player;
    [SerializeField] private GameStageManager gameStageManager;
    [SerializeField] private EnemyController enemyController;
    private int _lootCountdownSeconds;

    public void ShowLootCountdown(int seconds)
    {
        if (_lootCountdownSeconds == seconds)
            return;

        Label countdown = gameUI.GetComponent<UIDocument>()?.rootVisualElement?.Q<Label>("LootCountdown");
        if (countdown == null)
            return;

        _lootCountdownSeconds = seconds;
        countdown.style.display = seconds > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        if (seconds > 0)
            countdown.text = $"Collect remaining loot · {seconds}s";
    }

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
            case ShopItemType.ShipBlock:
                if (shipBuilder.BeginPlacingItem(itemOption))
                    shopController.MakeShopUIVisible(false);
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

    public void OnItemPlaced()
    {
        gameStageManager.SetGameStage(GameStage.Battle);
    }

    public void CancelCurrentPurchase()
    {
        shipBuilder.CancelCurrentPlacement();
        shopController.MakeShopUIVisible(true);
    }

    internal int GetFreeWeaponMountCount()
    {
        return shipBuilder.FreeWeaponMountCount();
    }
}
