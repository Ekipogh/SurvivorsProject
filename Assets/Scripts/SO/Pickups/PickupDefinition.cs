using UnityEngine;

public abstract class PickupDefinition : ScriptableObject
{
    public virtual bool CanApply(Player player) => true;
    public abstract bool TryApply(Player player);
}
