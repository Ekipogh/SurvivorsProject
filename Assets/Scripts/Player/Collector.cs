using System;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class Collector : MonoBehaviour
{
    [SerializeField] Player player;
    CircleCollider2D circleCollider2D;

    void Start()
    {
        circleCollider2D = GetComponent<CircleCollider2D>();
    }

    public void IncreaseSize(float additionalSize)
    {
        circleCollider2D.radius += additionalSize;
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        collision.GetComponent<PickUp>()?.PickupDefinition.PickUp(player);
    }
}
