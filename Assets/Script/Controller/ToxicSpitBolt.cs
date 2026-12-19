using UnityEngine;

// =============================================================
// TOXIC SPIT BOLT
//
// The glob of poison the Toxic Toad spits. It flies straight toward
// where the player WAS when it was spat, so you can dodge by moving.
//   - hits the player        -> damage, and it splashes
//   - hits a wall / platform -> it splashes and leaves a small puddle
//   - passes through enemies and other triggers
// =============================================================

public class ToxicSpitBolt : MonoBehaviour
{
    public float damage = 10f;
    public float speed = 8.5f;
    public float lifetime = 4f;
    public Vector2 direction = Vector2.right;

    // set by the toad
    public Sprite[] splashFrames;
    public Sprite[] puddleFrames;
    public float puddleDamage = 4f;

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

            Splash(false);
            return;
        }

        if (other.isTrigger)
            return;

        if (other.CompareTag("Enemy") || other.gameObject.layer == LayerMask.NameToLayer("Enemy"))
            return;

        // it hit the ground or a wall
        Splash(true);
    }

    private void Splash(bool leavePuddle)
    {
        ToxicToadAI.SpawnSplash(transform.position, splashFrames, 1.2f);

        if (leavePuddle)
            ToxicToadAI.SpawnPuddle(transform.position, puddleFrames, puddleDamage, 1.1f, 2.5f);

        Destroy(gameObject);
    }
}
