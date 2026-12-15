using UnityEngine;

public class Bullet : MonoBehaviour
{
    public int damage = 1;
    public float lifetime = 3f;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Ignore the player
        if (collision.CompareTag("Player")) return;

        // Check if we hit an enemy (adjust method name to match your EnemyAI/EnemyHealth script)
        if (collision.CompareTag("Enemy"))
        {
            // Example: collision.GetComponent<EnemyHealth>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
        else if (!collision.isTrigger)
        {
            // Destroy bullet if it hits a wall
            Destroy(gameObject);
        }
    }
}
