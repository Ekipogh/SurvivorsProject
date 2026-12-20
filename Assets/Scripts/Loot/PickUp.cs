using UnityEngine;

public class PickUp : MonoBehaviour
{
    [SerializeField] private PickupDefinition pickupDefinition;

    public PickupDefinition PickupDefinition
    {
        get => pickupDefinition;
        set => pickupDefinition = value;
    }

    void Start()
    {
        if (!pickupDefinition)
        {
            Debug.LogError("Pickup Definition is not definied");
        }
    }
}