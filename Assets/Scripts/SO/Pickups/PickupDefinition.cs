using UnityEngine;

public abstract class PickupDefinition : ScriptableObject
{
    public abstract void PickUp(Player player);
}
