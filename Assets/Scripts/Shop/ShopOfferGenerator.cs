using System;
using System.Collections.Generic;

public class ShopOfferGenerator
{
    private readonly ShopCatalogSnapshot catalog;

    public ShopOfferGenerator(ShopCatalogSnapshot catalog)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public ShopItemOption[] GenerateOffers(int completedBattleCount, int seed, int numberOfFreeMountPoints)
    {
        int tierIndex = 0;
        int count = Math.Max(0, completedBattleCount);
        for (int i = 1; i < catalog.Tiers.Count; i++)
            if (catalog.Tiers[i].MinimumCompletedBattles <= count) tierIndex = i;
        var tier = catalog.Tiers[tierIndex];
        var offers = new ShopItemOption[3];
        offers[0] = new ShopItemOption
        {
            ItemType = ShopItemType.ShipBlock, DisplayName = catalog.BaseBlock.DisplayName,
            Cost = Price(catalog.BaseBlock.BaseCost, tier.CostMultiplier), IsPurchasable = true
        };

        if (numberOfFreeMountPoints <= 0)
            return DisableWeaponSlots(offers, "No free mount points available");

        var eligible = new List<WeaponDefinition>();
        foreach (WeaponDefinition weapon in catalog.Weapons)
            if (weapon.MinimumTier <= tierIndex && (tier.AllWeaponLevels || weapon.WeaponLevel <= tier.MaximumWeaponLevel))
                eligible.Add(weapon);

        if (eligible.Count == 0)
            return DisableWeaponSlots(offers, "No eligible weapons");

        var random = new Random(unchecked(seed * 397 ^ count));
        int firstIndex = random.Next(eligible.Count);
        WeaponDefinition first = eligible[firstIndex];
        eligible.RemoveAt(firstIndex);
        WeaponDefinition second = eligible.Count == 0 ? first : SelectDifferentWeapon(eligible, first, random);
        offers[1] = CreateWeaponOffer(first, tier);
        offers[2] = CreateWeaponOffer(second, tier);

        if (catalog.Upgrades.Count > 0 && random.NextDouble() < tier.UpgradeProbability)
        {
            var upgrade = catalog.Upgrades[random.Next(catalog.Upgrades.Count)];
            offers[2] = new ShopItemOption { CatalogId = upgrade.CatalogId, ItemType = ShopItemType.Upgrade,
                DisplayName = upgrade.DisplayName, Cost = Price(upgrade.Cost, tier.CostMultiplier),
                IsPurchasable = false, DisabledReason = "Coming soon" };
        }
        return offers;
    }

    private static ShopItemOption[] DisableWeaponSlots(ShopItemOption[] offers, string reason)
    {
        offers[1] = CreateUnavailableWeaponOffer(reason);
        offers[2] = CreateUnavailableWeaponOffer(reason);
        return offers;
    }

    private static ShopItemOption CreateWeaponOffer(WeaponDefinition weapon, TierDefinition tier)
    {
        return new ShopItemOption
        {
            CatalogId = weapon.CatalogId,
            ItemType = ShopItemType.Weapon,
            DisplayName = weapon.DisplayName,
            Cost = Price(weapon.BaseCost, tier.CostMultiplier),
            WeaponPrefab = weapon.WeaponPrefab,
            WeaponLevel = weapon.WeaponLevel,
            IsPurchasable = true
        };
    }

    private static ShopItemOption CreateUnavailableWeaponOffer(string reason)
    {
        return new ShopItemOption
        {
            ItemType = ShopItemType.Weapon,
            DisplayName = "Weapon unavailable",
            Cost = 0,
            IsPurchasable = false,
            DisabledReason = reason
        };
    }

    private static WeaponDefinition SelectDifferentWeapon(List<WeaponDefinition> eligible,
        WeaponDefinition first, Random random)
    {
        var candidates = new List<WeaponDefinition>();
        int bestRank = -1;
        foreach (WeaponDefinition weapon in eligible)
        {
            // Prefab variety takes precedence over level variety.
            int rank = (weapon.WeaponPrefab != first.WeaponPrefab ? 2 : 0) +
                       (weapon.WeaponLevel != first.WeaponLevel ? 1 : 0);
            if (rank < bestRank)
                continue;
            if (rank > bestRank)
            {
                bestRank = rank;
                candidates.Clear();
            }
            candidates.Add(weapon);
        }

        return candidates[random.Next(candidates.Count)];
    }

    private static float Price(int cost, float multiplier) => (float)Math.Min(float.MaxValue, (double)cost * multiplier);
}
