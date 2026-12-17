using System;
using System.Collections.Generic;

public class ShopOfferGenerator
{
    private readonly ShopCatalogSnapshot catalog;

    public ShopOfferGenerator(ShopCatalogSnapshot catalog)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public ShopItemOption[] GenerateOffers(int completedBattleCount, int seed)
    {
        int tierIndex = 0;
        int count = Math.Max(0, completedBattleCount);
        for (int i = 1; i < catalog.Tiers.Count; i++)
            if (catalog.Tiers[i].MinimumCompletedBattles <= count) tierIndex = i;
        var tier = catalog.Tiers[tierIndex];
        int rotationSeed = unchecked(seed * 397 ^ count);
        var random = new Random(rotationSeed);
        var offers = new ShopItemOption[3];
        offers[0] = new ShopItemOption
        {
            ItemType = ShopItemType.ShipBlock, DisplayName = catalog.BaseBlock.DisplayName,
            Cost = Price(catalog.BaseBlock.BaseCost, tier.CostMultiplier), IsPurchasable = true
        };

        var eligible = new List<WeaponDefinition>();
        foreach (var weapon in catalog.Weapons)
            if (weapon.MinimumTier <= tierIndex && (tier.AllWeaponLevels || weapon.WeaponLevel <= tier.MaximumWeaponLevel))
                eligible.Add(weapon);

        if (eligible.Count == 0)
        {
            offers[1] = CreateUnavailableWeaponOffer("No eligible weapons");
            offers[2] = CreateUnavailableWeaponOffer("No eligible weapons");
        }
        else
        {
            var firstWeapon = eligible[random.Next(eligible.Count)];
            offers[1] = CreateWeaponOffer(firstWeapon, tier);
            eligible.Remove(firstWeapon);

            if (eligible.Count == 0)
            {
                offers[2] = CreateWeaponOffer(firstWeapon, tier);
            }
            else
            {
                var secondWeapon = SelectDifferentWeapon(eligible, firstWeapon, random);
                offers[2] = CreateWeaponOffer(secondWeapon, tier);
            }
        }

        // Replace only the second variable slot, and only when a real weapon is available.
        if (offers[1].CatalogId.HasValue && catalog.Upgrades.Count > 0 && random.NextDouble() < tier.UpgradeProbability)
        {
            var upgrade = catalog.Upgrades[random.Next(catalog.Upgrades.Count)];
            offers[2] = new ShopItemOption { CatalogId = upgrade.CatalogId, ItemType = ShopItemType.Upgrade,
                DisplayName = upgrade.DisplayName, Cost = Price(upgrade.Cost, tier.CostMultiplier),
                IsPurchasable = false, DisabledReason = "Coming soon" };
        }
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
            WeaponType = weapon.WeaponType,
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
        var candidates = eligible.FindAll(weapon =>
            weapon.WeaponType != first.WeaponType && weapon.WeaponLevel != first.WeaponLevel);
        if (candidates.Count == 0)
            candidates = eligible.FindAll(weapon => weapon.WeaponType != first.WeaponType);
        if (candidates.Count == 0)
            candidates = eligible.FindAll(weapon => weapon.WeaponLevel != first.WeaponLevel);
        if (candidates.Count == 0)
            candidates = eligible;

        return candidates[random.Next(candidates.Count)];
    }

    private static float Price(int cost, float multiplier) => (float)Math.Min(float.MaxValue, (double)cost * multiplier);
}
