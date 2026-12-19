using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BaseBlockInfo
{
    public string DisplayName;
    public int BaseCost;
}

[System.Serializable]
public class WeaponEntry
{
    public int CatalogId;
    public string DisplayName;
    public int WeaponLevel;
    public int BaseCost;
    public int MinimumTier;
    public GameObject weaponPrefab;
}

[System.Serializable]
public class UpgradeEntry
{
    public int CatalogId;
    public string DisplayName;
    public int Cost;
}

[System.Serializable]
public class ProgressionTier
{
    public int MinimumGameLevel;
    public int MaximumWeaponLevel;
    public float CostMultiplier = 1f;
    public bool AllWeaponLevels;
    public float UpgradeProbability;
}

[CreateAssetMenu(fileName = "ShopCatalog", menuName = "ScriptableObjects/ShopCatalog", order = 1)]
public class ShopCatalog : ScriptableObject
{
    public BaseBlockInfo baseBlockInfo;
    public WeaponEntry[] weaponEntries;
    public UpgradeEntry[] upgradeEntries;
    public ProgressionTier[] progressionTiers;

    public int Seed = 0;

    public ShopCatalogSnapshot CreateSnapshot(Action<string> reportWarning = null)
    {
        Action<string> warn = reportWarning ?? (message => Debug.LogWarning(message, this));
        var tiers = new List<TierDefinition>();
        bool validTiers = progressionTiers != null && progressionTiers.Length > 0;
        int previousThreshold = -1;
        if (validTiers)
        {
            foreach (var tier in progressionTiers)
            {
                if (tier == null || tier.MinimumGameLevel <= previousThreshold ||
                    (tiers.Count == 0 && tier.MinimumGameLevel != 0) ||
                    (!tier.AllWeaponLevels && tier.MaximumWeaponLevel < 1) ||
                    !Finite(tier.CostMultiplier) || tier.CostMultiplier <= 0 ||
                    !Finite(tier.UpgradeProbability) || tier.UpgradeProbability < 0 || tier.UpgradeProbability > 1)
                { validTiers = false; break; }
                tiers.Add(new TierDefinition(tier.MinimumGameLevel, tier.MaximumWeaponLevel,
                    tier.AllWeaponLevels, tier.CostMultiplier, tier.UpgradeProbability));
                previousThreshold = tier.MinimumGameLevel;
            }
        }
        if (!validTiers)
        {
            warn("ShopCatalog: invalid progression tiers; using default tiers.");
            tiers = new List<TierDefinition>(ShopCatalogSnapshot.DefaultTiers());
        }

        var block = new BaseBlockDefinition("Ship Block", 100);
        if (baseBlockInfo != null && !string.IsNullOrWhiteSpace(baseBlockInfo.DisplayName) && baseBlockInfo.BaseCost >= 0)
            block = new BaseBlockDefinition(baseBlockInfo.DisplayName, baseBlockInfo.BaseCost);
        else warn("ShopCatalog: invalid base block; using Ship Block, cost 100.");

        var ids = new HashSet<int>();
        var duplicates = new HashSet<int>();
        foreach (var entry in weaponEntries ?? Array.Empty<WeaponEntry>())
            if (entry != null && !ids.Add(entry.CatalogId)) duplicates.Add(entry.CatalogId);
        foreach (var entry in upgradeEntries ?? Array.Empty<UpgradeEntry>())
            if (entry != null && !ids.Add(entry.CatalogId)) duplicates.Add(entry.CatalogId);

        var weapons = new List<WeaponDefinition>();
        var upgrades = new List<UpgradeDefinition>();
        foreach (var entry in weaponEntries ?? Array.Empty<WeaponEntry>())
        {
            if (entry == null || duplicates.Contains(entry.CatalogId) || string.IsNullOrWhiteSpace(entry.DisplayName) ||
                entry.WeaponLevel < 1 || entry.BaseCost < 0 || entry.MinimumTier < 0 || entry.MinimumTier >= tiers.Count ||
                entry.weaponPrefab == null || !entry.weaponPrefab.TryGetComponent(out Weapon weaponPrefab))
            {
                warn($"ShopCatalog: invalid weapon entry (ID {entry?.CatalogId}); check unique ID, name, Weapon prefab, level, cost and tier. Entry excluded.");
                continue;
            }
            weapons.Add(new WeaponDefinition(entry.CatalogId, entry.DisplayName, weaponPrefab,
                entry.WeaponLevel, entry.BaseCost, entry.MinimumTier));
        }
        foreach (var entry in upgradeEntries ?? Array.Empty<UpgradeEntry>())
        {
            if (entry == null || duplicates.Contains(entry.CatalogId) || string.IsNullOrWhiteSpace(entry.DisplayName) || entry.Cost < 0)
            {
                warn($"ShopCatalog: invalid upgrade entry (ID {entry?.CatalogId}); check unique ID, name and cost. Entry excluded.");
                continue;
            }
            upgrades.Add(new UpgradeDefinition(entry.CatalogId, entry.DisplayName, entry.Cost));
        }
        if (weapons.Count == 0) warn("ShopCatalog: no valid weapons; unavailable offers will be shown.");
        return new ShopCatalogSnapshot(block, weapons, upgrades, tiers, Seed);
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private void OnValidate() => CreateSnapshot();
}
