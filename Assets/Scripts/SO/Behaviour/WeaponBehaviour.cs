using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    public abstract void Shoot(Weapon weapon);

    protected static SpriteRenderer DrawBeam(Weapon weapon, Vector3 start, Vector3 end,
        string effectName, Sprite sprite, Material material, float spriteWidth, float duration)
    {
        Vector3 segment = end - start;
        if (sprite == null || segment.sqrMagnitude == 0f)
            return null;

        var beam = new GameObject(effectName);
        beam.transform.SetParent(GameStageManager.Instance.BattleEffects, false);
        beam.transform.position = (start + end) * 0.5f;
        beam.transform.up = segment;
        Vector3 size = sprite.bounds.size;
        beam.transform.localScale = new Vector3(spriteWidth / size.x, segment.magnitude / size.y, 1f);

        var renderer = beam.AddComponent<SpriteRenderer>();
        SpriteRenderer weaponSprite = weapon.GetComponentInChildren<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = weaponSprite.sortingLayerID;
        renderer.sortingOrder = weaponSprite.sortingOrder + 1;
        Destroy(beam, duration);
        return renderer;
    }
}
