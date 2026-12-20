using UnityEngine;

[CreateAssetMenu(fileName = "SpeedBuffPickupDefinition", menuName = "Scriptable Objects/Pickups/Speed Buff")]
public class SpeedBuffPickupDefinition : TemporaryBonusPickupDefinition
{
    private const string SourceKey = "pickup.speed";
    [SerializeField, Min(0f)] private float speedBonus = 1.25f;

    internal override string BonusKey => SourceKey;
    protected override bool HasValidModifier => float.IsFinite(speedBonus) && speedBonus > 0f;

    internal override void ApplyModifier(Player player) => player.SetSpeedBonus(SourceKey, speedBonus);
    internal override void RemoveModifier(Player player) => player.RemoveSpeedBonus(SourceKey);
}
