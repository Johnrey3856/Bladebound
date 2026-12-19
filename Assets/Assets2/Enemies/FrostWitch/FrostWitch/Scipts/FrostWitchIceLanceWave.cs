using UnityEngine;

public class FrostWitchIceLanceWave : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 7f;
    [SerializeField] private float lifetime = 3f;

    [Header("Damage")]
    [SerializeField] private float damage = 20f;

    [Header("Target")]
    [SerializeField] private string targetTag = "Player";

    private Rigidbody2D rb;
    private Transform owner;

    private Vector2 direction;

    private bool initialized;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            Debug.LogError(
                "[Frost Witch Ice Lance] " +
                "Rigidbody2D is missing."
            );
        }

        Collider2D collider = GetComponent<Collider2D>();

        if (collider == null)
        {
            Debug.LogError(
                "[Frost Witch Ice Lance] " +
                "Collider2D is missing."
            );
        }
        else if (!collider.isTrigger)
        {
            Debug.LogWarning(
                "[Frost Witch Ice Lance] " +
                "Collider2D is NOT set to Is Trigger."
            );
        }
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Initialize(
        Vector2 newDirection,
        float newDamage,
        Transform newOwner)
    {
        direction = newDirection.normalized;

        damage = newDamage;

        owner = newOwner;

        initialized = true;
        hasHit = false;

        // =====================================================
        // MOVEMENT
        // =====================================================

        if (rb != null)
        {
            rb.linearVelocity =
                direction * speed;
        }

        // =====================================================
        // IGNORE ALL WITCH COLLIDERS
        // =====================================================

        Collider2D waveCollider =
            GetComponent<Collider2D>();

        if (waveCollider != null &&
            owner != null)
        {
            Collider2D[] ownerColliders =
                owner.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D ownerCollider
                     in ownerColliders)
            {
                if (ownerCollider != null)
                {
                    Physics2D.IgnoreCollision(
                        waveCollider,
                        ownerCollider,
                        true
                    );
                }
            }
        }

        // =====================================================
        // FLIP VISUAL
        // =====================================================

        SpriteRenderer sprite =
            GetComponent<SpriteRenderer>();

        if (sprite != null)
        {
            sprite.flipX = direction.x < 0f;
        }

        Debug.Log(
            "[Frost Witch] Ice Lance wave released."
        );
    }

    // =========================================================
    // TRIGGER DETECTION
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    // =========================================================
    // COLLISION DETECTION
    // =========================================================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryHit(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryHit(collision.collider);
    }

    // =========================================================
    // DAMAGE
    // =========================================================

    private void TryHit(Collider2D other)
    {
        if (!initialized)
            return;

        if (hasHit)
            return;

        if (other == null)
            return;

        Transform targetRoot =
            other.transform.root;

        // -----------------------------------------------------
        // IGNORE WITCH
        // -----------------------------------------------------

        if (owner != null &&
            targetRoot == owner.root)
        {
            return;
        }

        // -----------------------------------------------------
        // DEBUG
        // -----------------------------------------------------

        Debug.Log(
            $"[Frost Witch Ice Lance] " +
            $"Detected: {other.name} | " +
            $"Root: {targetRoot.name} | " +
            $"Tag: {targetRoot.tag}"
        );

        // -----------------------------------------------------
        // PLAYER CHECK
        // -----------------------------------------------------

        if (!targetRoot.CompareTag(targetTag))
            return;

        // -----------------------------------------------------
        // HIT
        // -----------------------------------------------------

        hasHit = true;

        targetRoot.SendMessage(
            "TakeDamage",
            damage,
            SendMessageOptions.DontRequireReceiver
        );

        Debug.Log(
            $"[Frost Witch] Ice Lance hit player " +
            $"for {damage} damage."
        );

        Destroy(gameObject);
    }
}