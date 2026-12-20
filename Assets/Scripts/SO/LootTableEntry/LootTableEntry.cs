using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "LootTableEntry", menuName = "Scriptable Objects/LootTableEntry")]
public class LootTableEntry : ScriptableObject
{
    public PickupDefinition PickupDefinition;
    public PickUp DropPrefab;
    [Range(0f, 1f)]
    public float Chance;
}
