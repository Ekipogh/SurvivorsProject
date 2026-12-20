using System.Collections.Generic;
using UnityEngine;

public class Rocket : MonoBehaviour
{
    public GameObject ExplosionPrefab;
    private float _explosionRadius = 5f;

    public List<Enemy> Enemies;

    void OnTriggerEnter(Collider other)
    {
        // if hit an enemy or an object
        if (other.CompareTag("Enemy") || other.CompareTag("CollidableObject"))
        {
            // spawn a explosion effect
            Instantiate(ExplosionPrefab, transform.position, Quaternion.identity);
            // damage enemies in radius
            Collider[] hitColliders = Physics.OverlapSphere(transform.position, _explosionRadius);
            foreach (var hitCollider in hitColliders)
            {
                if (hitCollider.CompareTag("Enemy"))
                {
                    hitCollider.GetComponent<Enemy>().ChangeHealth(-50f);
                }
            }
        }
    }
}
