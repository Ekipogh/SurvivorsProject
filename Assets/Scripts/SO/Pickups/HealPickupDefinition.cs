using UnityEngine;

[CreateAssetMenu (fileName = "HealPickUpDefinition", menuName = "Scriptable Objects/Pickups/HealPickUpDefinition")]
public class HealPickupDefinition : PickupDefinition
{
    public float HealAmount = 10f;

    public override bool CanApply(Player player) =>
        HealAmount > 0f && player.Stats.CurrentHealth < player.Stats.MaxHealth;

    public override bool TryApply(Player player)
    {
        if (!CanApply(player))
        {
            return false;
        }

        float previousHealth = player.Stats.CurrentHealth;
        player.ChangeHealth(HealAmount);
        return player.Stats.CurrentHealth > previousHealth;
    }
}
