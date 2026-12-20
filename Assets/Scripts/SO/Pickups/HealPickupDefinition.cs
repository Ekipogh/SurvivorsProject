using UnityEngine;

[CreateAssetMenu (fileName = "HealPickUpDefinition", menuName = "Scriptable Objects/Pickups/HealPickUpDefinition")]
public class HealPickUpDefinition : PickupDefinition
{
    public float HealAmount = 10f;
    public override void PickUp(Player player)
    {
        player.ChangeHealth(HealAmount);
    }
}