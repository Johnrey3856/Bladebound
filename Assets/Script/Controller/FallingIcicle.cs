using System.Collections;
using UnityEngine;

// =============================================================
// FALLING ICICLE
//
// Hangs from the ceiling. When the player walks underneath it,
// it trembles for a moment (a warning!) and then drops.
//   - hits the player  -> damage, then it shatters
//   - hits the ground  -> it shatters
// A few seconds later a new icicle grows back in the same place.
// =============================================================

[RequireComponent(typeof(BoxCollider2D))]
public class FallingIcicle : MonoBehaviour
{
    [Header("Damage")]
    public float damage = 15f;

    [Header("When does it fall?")]
    [Tooltip("The player must be within this distance to the left or right.")]
    public float triggerHalfWidth = 2.2f;

    [Tooltip("...and no further than this far below the icicle.")]
    public float triggerDistanceBelow = 14f;

    [Tooltip("How long it trembles before dropping.")]
    public float warningTime = 0.55f;

    [Header("After it falls")]
    public float regrowTime = 5f;
    public float gravityScale = 3.5f;

    private enum State { Hanging, Warning, Falling, Gone }

    private State state = State.Hanging;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Collider2D hitbox;
    private Transform player;
    private Vector3 home;
    private bool hasHurtPlayer;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        hitbox = GetComponent<Collider2D>();
        hitbox.isTrigger = true;

        body = GetComponent<Rigidbody2D>();

        if (body == null)
            body = gameObject.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = gravityScale;

        home = transform.position;
    }

    private void Update()
    {
        if (state != State.Hanging)
            return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");

            if (found != null)
                player = found.transform;

            return;
        }

        float sideways = Mathf.Abs(player.position.x - transform.position.x);
        float below = transform.position.y - player.position.y;

        if (sideways <= triggerHalfWidth && below > 0.5f && below <= triggerDistanceBelow)
            StartCoroutine(WarnThenDrop());
    }

    private IEnumerator WarnThenDrop()
    {
        state = State.Warning;

        float timer = 0f;

        while (timer < warningTime)
        {
            timer += Time.deltaTime;

            transform.position = home + new Vector3(Random.Range(-0.06f, 0.06f), 0f, 0f);

            yield return null;
        }

        transform.position = home;

        hasHurtPlayer = false;
        state = State.Falling;

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = gravityScale;
        body.linearVelocity = Vector2.zero;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (state != State.Falling)
            return;

        if (other.CompareTag("Player"))
        {
            if (!hasHurtPlayer)
            {
                hasHurtPlayer = true;

                PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(damage);
            }

            Shatter();
            return;
        }

        // solid, non-trigger ground / platforms / crates
        if (!other.isTrigger && !other.CompareTag("Enemy") && other.gameObject.layer != LayerMask.NameToLayer("Enemy"))
            Shatter();
    }

    private void Shatter()
    {
        if (state == State.Gone)
            return;

        state = State.Gone;

        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;

        sprite.enabled = false;
        hitbox.enabled = false;

        StartCoroutine(Regrow());
    }

    private IEnumerator Regrow()
    {
        yield return new WaitForSeconds(regrowTime);

        transform.position = home;

        sprite.enabled = true;
        hitbox.enabled = true;

        state = State.Hanging;
    }
}
