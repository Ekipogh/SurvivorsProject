using UnityEngine;

public class ShopOfferGenerator
{
    private ShopCatalog shopCatalog;

    public ShopOfferGenerator(ShopCatalog shopCatalog)
    {
        this.shopCatalog = shopCatalog;
    }

    public ShopItemOption[] GenerateOffers(int level, int seed)
    {
        ShopItemOption[] offers = new ShopItemOption[3];
        var progressionTiers = shopCatalog.progressionTiers;
        var progressionTier = progressionTiers[Mathf.Min(level, progressionTiers.Length - 1)];
        var costMultiplier = progressionTier.CostMultiplier;

        offers[0] = new ShopItemOption
        {
            ItemType = ShopItemType.ShipBlock,
            Cost = shopCatalog.baseBlockInfo.BaseCost * costMultiplier,
            DisplayName = "Ship Block",
        };

        var weaponEntries = shopCatalog.weaponEntries;
        var upgradeEntries = shopCatalog.upgradeEntries;
        var upgradeProbability = progressionTier.UpgradeProbability;
        var random = new System.Random(seed);

        for (int i = 1; i < offers.Length; i++)
        {
            if (random.NextDouble() < upgradeProbability)
            {
                var upgradeEntry = upgradeEntries[random.Next(upgradeEntries.Length)];
                offers[i] = new ShopItemOption
                {
                    ItemType = ShopItemType.Upgrade,
                    Cost = upgradeEntry.Cost * costMultiplier,
                    DisplayName = upgradeEntry.DisplayName,
                };
                continue;
            }

            var weaponEntry = weaponEntries[random.Next(weaponEntries.Length)];
            offers[i] = new ShopItemOption
            {
                ItemType = ShopItemType.Weapon,
                Cost = weaponEntry.BaseCost * costMultiplier,
                DisplayName = weaponEntry.DisplayName,
                WeaponType = weaponEntry.WeaponType,
                WeaponLevel = weaponEntry.WeaponLevel,
            };
        }
        return offers;
    }
}
