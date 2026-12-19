using UnityEngine;
using UnityEngine.Serialization;

public class ExplosionEffect : MonoBehaviour
{
    public void DestroyExplosion()
    {
        Destroy(gameObject);
    }
}
