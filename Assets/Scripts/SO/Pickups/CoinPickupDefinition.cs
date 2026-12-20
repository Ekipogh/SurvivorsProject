using UnityEngine;

[CreateAssetMenu(fileName = "CoinPickupDefinition", menuName = "Scriptable Objects/Pickups/CoinPickupDefinition")]
public class CoinPickupDefinition : PickupDefinition
{
    public int CoinValue = 50;
    public override bool TryApply(Player player)
    {
        player.RewardPoints(CoinValue);
        return true;
    }
}
