using UnityEngine;

public class FrostWitchProjectile : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private float speed = 8f;
    [SerializeField] private float damage = 15f;
    [SerializeField] private float lifetime = 3f;

    [Header("Target")]
    [SerializeField] private string targetTag = "Player";

    [Header("Spawn Protection")]
    [SerializeField] private float spawnProtectionTime = 0.15f;

    private Rigidbody2D rb;
    private Collider2D projectileCollider;

    private Transform owner;
    private bool initialized;
    private float spawnProtectionTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();

        if (rb == null)
        {
            Debug.LogError(
                "[Frost Witch Projectile] " +
                "Rigidbody2D missing."
            );
        }

        if (projectileCollider == null)
        {
            Debug.LogError(
                "[Frost Witch Projectile] " +
                "Collider2D missing."
            );
        }
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (spawnProtectionTimer > 0f)
            spawnProtectionTimer -= Time.deltaTime;
    }

    public void Initialize(
        Vector2 direction,
        float newDamage,
        Transform newOwner)
    {
        owner = newOwner;
        damage = newDamage;
        initialized = true;

        spawnProtectionTimer =
            spawnProtectionTime;

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (projectileCollider == null)
            projectileCollider = GetComponent<Collider2D>();

        // =====================================================
        // IGNORE EVERY COLLIDER BELONGING TO THE WITCH
        // =====================================================

        if (owner != null &&
            projectileCollider != null)
        {
            Collider2D[] ownerColliders =
                owner.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D ownerCollider
                     in ownerColliders)
            {
                if (ownerCollider != null)
                {
                    Physics2D.IgnoreCollision(
                        projectileCollider,
                        ownerCollider,
                        true
                    );
                }
            }
        }

        // =====================================================
        // MOVEMENT
        // =====================================================

        if (rb != null)
        {
            rb.linearVelocity =
                direction.normalized * speed;
        }

        // =====================================================
        // ROTATION
        // =====================================================

        if (direction.sqrMagnitude > 0.001f)
        {
            float angle =
                Mathf.Atan2(
                    direction.y,
                    direction.x
                ) * Mathf.Rad2Deg;

            transform.rotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    angle
                );
        }

        Debug.Log(
            "[Frost Witch Projectile] Initialized."
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized)
            return;

        // =====================================================
        // SPAWN PROTECTION
        // =====================================================

        if (spawnProtectionTimer > 0f)
            return;

        // =====================================================
        // IGNORE WITCH
        // =====================================================

        if (owner != null &&
            other.transform.root == owner.root)
        {
            return;
        }

        // =====================================================
        // PLAYER
        // =====================================================

        if (other.transform.root.CompareTag(targetTag))
        {
            other.transform.root.SendMessage(
                "TakeDamage",
                damage,
                SendMessageOptions.DontRequireReceiver
            );

            Debug.Log(
                $"[Frost Witch Projectile] " +
                $"Player hit for {damage} damage."
            );

            Destroy(gameObject);

            return;
        }

        // =====================================================
        // IGNORE ALL OTHER TRIGGERS
        // =====================================================

        // This is important.
        // The projectile should NOT disappear simply because
        // it touched another trigger such as FrostNovaHitbox.

        if (other.isTrigger)
            return;

        // =====================================================
        // SOLID OBJECT
        // =====================================================

        Destroy(gameObject);
    }
}