using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PickUp : MonoBehaviour
{
    [SerializeField] private PickupDefinition pickupDefinition;
    [SerializeField, Min(0f)] private float homingSpeed = 10f;
    private Rigidbody2D _body;
    private ShipBlock _targetBlock;
    private bool _consumed;

    private static bool CanCollectLoot =>
        GameStageManager.Instance && GameStageManager.Instance.CanCollectLoot;

    public PickupDefinition PickupDefinition
    {
        get => pickupDefinition;
        set => pickupDefinition = value;
    }

    public bool TryCollect(Player player)
    {
        if (!CanCollectLoot || !CanCollect(player) || !pickupDefinition.TryApply(player))
        {
            return false;
        }

        _consumed = true;
        Destroy(gameObject);
        return true;
    }

    private bool CanCollect(Player player) =>
        !_consumed && player && player.isActiveAndEnabled && pickupDefinition && pickupDefinition.CanApply(player);

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        // A stationary repair must keep receiving overlap callbacks while the ship is nearby.
        _body.sleepMode = RigidbodySleepMode2D.NeverSleep;
    }

    private void FixedUpdate()
    {
        if (!_targetBlock || !_targetBlock.isActiveAndEnabled || !CanCollectLoot || !CanCollect(_targetBlock.Owner))
        {
            _targetBlock = null;
            return;
        }

        Vector2 nextPosition = Vector2.MoveTowards(_body.position, _targetBlock.transform.position,
            homingSpeed * Time.fixedDeltaTime);
        _body.MovePosition(nextPosition);
    }

    private void OnDisable()
    {
        _targetBlock = null;
    }

    private void OnTriggerEnter2D(Collider2D other) => HandleContact(other);

    private void OnTriggerStay2D(Collider2D other) => HandleContact(other);

    private void HandleContact(Collider2D other)
    {
        if (_consumed || !isActiveAndEnabled || !CanCollectLoot)
        {
            return;
        }

        ShipBlock block = other.GetComponentInParent<ShipBlock>();
        if (!block || !block.isActiveAndEnabled || (_targetBlock && _targetBlock.Owner != block.Owner))
        {
            return;
        }

        if (!other.isTrigger && other.transform == block.transform)
        {
            TryCollect(block.Owner);
        }
        else if (!_targetBlock && other == block.LootAttractionTrigger && CanCollect(block.Owner))
        {
            _targetBlock = block;
        }
    }

    void Start()
    {
        if (!pickupDefinition)
        {
            Debug.LogError("Pickup Definition is not definied");
        }
    }
}
