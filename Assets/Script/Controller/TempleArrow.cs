using UnityEngine;

// =============================================================
// TEMPLE ARROW
//
// Fired by an ArrowLauncher. Flies in a straight line.
//   - hits the player        -> damage, then it disappears
//   - hits a wall / platform -> it disappears
//   - passes through enemies and other triggers
// =============================================================

public class TempleArrow : MonoBehaviour
{
    public float speed = 11f;
    public float damage = 10f;
    public int direction = 1;
    public float lifetime = 2.6f;
    public Transform owner;

    private float age;

    private void Update()
    {
        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        age += Time.deltaTime;

        if (age >= lifetime)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
            return;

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
