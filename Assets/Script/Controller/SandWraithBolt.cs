using UnityEngine;

// =============================================================
// SAND WRAITH BOLT
//
// The glowing ball of sand the Sand Wraith throws. It flies in a
// straight line toward where the player WAS when it was cast, so
// you can dodge it by moving.
//   - hits the player        -> damage, then it disappears
//   - hits a wall / platform -> it disappears
//   - passes through enemies and other triggers
// =============================================================

public class SandWraithBolt : MonoBehaviour
{
    public float damage = 12f;
    public float speed = 9f;
    public float lifetime = 4.5f;
    public Vector2 direction = Vector2.right;

    private float age;

    private void Start()
    {
        direction = direction.sqrMagnitude < 0.0001f ? Vector2.right : direction.normalized;

        // the picture faces right, so turn it to face the way it flies
        transform.right = direction;
    }

    private void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        age += Time.deltaTime;

        if (age >= lifetime)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

            if (health != null)
                health.TakeDamage(damage);

            Destroy(gameObject);
            return;
        }

        if (other.isTrigger)
            return;

        if (other.CompareTag("Enemy") || other.gameObject.layer == LayerMask.NameToLayer("Enemy"))
            return;

        Destroy(gameObject);
    }
}
