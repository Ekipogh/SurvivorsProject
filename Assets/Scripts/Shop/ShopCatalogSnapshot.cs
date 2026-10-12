using System;
using System.Collections.Generic;

public sealed class BaseBlockDefinition
{
    public string DisplayName { get; }
    public int BaseCost { get; }
    public BaseBlockDefinition(string displayName, int baseCost)
    { DisplayName = displayName; BaseCost = baseCost; }
}

public sealed class WeaponDefinition
{
    public int CatalogId { get; }
    public string DisplayName { get; }
    public WeaponType WeaponType { get; }
    public int WeaponLevel { get; }
    public int BaseCost { get; }
    public int MinimumTier { get; }
    public WeaponDefinition(int catalogId, string displayName, WeaponType weaponType,
        int weaponLevel, int baseCost, int minimumTier)
    {
        CatalogId = catalogId; DisplayName = displayName; WeaponType = weaponType;
        WeaponLevel = weaponLevel; BaseCost = baseCost; MinimumTier = minimumTier;
    }
}

public sealed class UpgradeDefinition
{
    public int CatalogId { get; }
    public string DisplayName { get; }
    public int Cost { get; }
    public UpgradeDefinition(int catalogId, string displayName, int cost)
    { CatalogId = catalogId; DisplayName = displayName; Cost = cost; }
}

public sealed class TierDefinition
{
    public int MinimumCompletedBattles { get; }
    public int MaximumWeaponLevel { get; }
    public bool AllWeaponLevels { get; }
    public float CostMultiplier { get; }
    public float UpgradeProbability { get; }
    public TierDefinition(int minimumCompletedBattles, int maximumWeaponLevel,
        bool allWeaponLevels, float costMultiplier, float upgradeProbability)
    {
        MinimumCompletedBattles = minimumCompletedBattles; MaximumWeaponLevel = maximumWeaponLevel;
        AllWeaponLevels = allWeaponLevels; CostMultiplier = costMultiplier;
        UpgradeProbability = upgradeProbability;
    }
}

// Constructed only by the validating catalog adapter. No Unity object references.
public sealed class ShopCatalogSnapshot
{
    public BaseBlockDefinition BaseBlock { get; }
    public IReadOnlyList<WeaponDefinition> Weapons { get; }
    public IReadOnlyList<UpgradeDefinition> Upgrades { get; }
    public IReadOnlyList<TierDefinition> Tiers { get; }
    public int Seed { get; }

    internal ShopCatalogSnapshot(BaseBlockDefinition baseBlock, IEnumerable<WeaponDefinition> weapons,
        IEnumerable<UpgradeDefinition> upgrades, IEnumerable<TierDefinition> tiers, int seed)
    {
        BaseBlock = baseBlock;
        Weapons = new List<WeaponDefinition>(weapons).AsReadOnly();
        Upgrades = new List<UpgradeDefinition>(upgrades).AsReadOnly();
        Tiers = new List<TierDefinition>(tiers).AsReadOnly();
        Seed = seed;
    }

    internal static TierDefinition[] DefaultTiers() => new[]
    {
        new TierDefinition(0, 1, false, 1f, 0f),
        new TierDefinition(2, 2, false, 1f, .1f),
        new TierDefinition(5, 3, false, 1f, .2f),
        new TierDefinition(9, 1, true, 1f, .3f)
    };

    public static ShopCatalogSnapshot CreateFallback() => new ShopCatalogSnapshot(
        new BaseBlockDefinition("Ship Block", 100), Array.Empty<WeaponDefinition>(),
        Array.Empty<UpgradeDefinition>(), DefaultTiers(), 0);
}
