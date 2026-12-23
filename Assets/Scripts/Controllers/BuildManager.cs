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

    private VisualElement GameUIRoot => gameUI.GetComponent<UIDocument>()?.rootVisualElement;

    public void ShowKillProgress(GameStats stats)
    {
        Label progress = GameUIRoot?.Q<Label>("KillProgress");
        if (progress != null)
            progress.text = $"☠️ {stats.EnemyKills}/{stats.KillsRequired}";
    }

    public bool ShowBattleSummary(GameStats stats, GameStage resultStage, Action action)
    {
        VisualElement root = GameUIRoot;
        VisualElement summary = root?.Q("BattleResult");
        if (summary == null)
            return false;

        root.Q("BattleHud").style.display = DisplayStyle.None;
        root.Q<Label>("ResultTitle").text = resultStage switch
        {
            GameStage.Victory => "Victory — Run Totals",
            GameStage.GameOver => "Game Over — Run Totals",
            _ => "Battle Complete"
        };
        root.Q<Label>("ResultKills").text = resultStage == GameStage.BattleSummary
            ? $"{stats.EnemyKills}/{stats.KillsRequired}"
            : stats.EnemyKills.ToString();
        root.Q<Label>("ResultDamageDealt").text = stats.DamageDealt.ToString("0.##");
        root.Q<Label>("ResultDamageReceived").text = stats.DamageReceived.ToString("0.##");
        root.Q<Label>("ResultHealing").text = stats.HealingDone.ToString("0.##");
        root.Q<Label>("ResultPoints").text = stats.PointsEarned.ToString("0.##");
        TimeSpan elapsed = TimeSpan.FromSeconds(stats.BattleTime);
        root.Q<Label>("ResultTime").text = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";

        Button button = root.Q<Button>("ResultAction");
        button.text = resultStage switch
        {
            GameStage.Victory => "Play Again",
            GameStage.GameOver => "Retry",
            _ => "Continue to Shop"
        };
        button.clicked += action;
        summary.style.display = DisplayStyle.Flex;
        button.schedule.Execute(button.Focus);
        return true;
    }

    public void ShowLootCountdown(int seconds)
    {
        if (_lootCountdownSeconds == seconds)
            return;

        Label countdown = GameUIRoot?.Q<Label>("LootCountdown");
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
        gameStageManager.StartNextBattle();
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

    internal void ShowBattleNumber(GameStats gameStats)
    {
        Label battleNumber = GameUIRoot?.Q<Label>("BattleNumber");
        if (battleNumber != null)
        {
            battleNumber.text = $"Battle #{gameStats.GameLevel + 1}";
        }
    }
}
