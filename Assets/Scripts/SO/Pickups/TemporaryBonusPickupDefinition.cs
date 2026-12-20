using UnityEngine;

public abstract class TemporaryBonusPickupDefinition : PickupDefinition
{
    [SerializeField, Min(0f)] private float duration = 3f;

    internal float Duration => duration;
    internal abstract string BonusKey { get; }
    protected abstract bool HasValidModifier { get; }

    public sealed override bool CanApply(Player player) =>
        player && player.isActiveAndEnabled && float.IsFinite(duration) && duration > 0f && HasValidModifier;

    public sealed override bool TryApply(Player player) =>
        player && player.TryApplyTemporaryBonus(this);

    internal abstract void ApplyModifier(Player player);
    internal abstract void RemoveModifier(Player player);
}
