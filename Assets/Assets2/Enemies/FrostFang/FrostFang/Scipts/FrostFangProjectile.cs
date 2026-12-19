using UnityEngine;

public class FrostFangProjectile : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;

    [Header("General Settings")]
    [SerializeField] private bool destroyOnEnvironmentHit = true;

    [Header("Knockback")]
    [SerializeField] private float shockwaveKnockback = 8f;
    [SerializeField] private float shockwaveUpwardForce = 2.5f;

    private float damage;
    private string playerTag;

    private Transform owner;

    private bool initialized;
    private bool hasHit;

    // Prevents the projectile from immediately colliding
    // with FrostFang when it spawns.
    private float spawnGraceTimer;

    private enum ProjectileType
    {
        Normal,
        GroundWave,
        Falling
    }

    private ProjectileType projectileType;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.freezeRotation = true;
    }

    // =========================================================
    // NORMAL PROJECTILE
    // =========================================================

    public void InitializeStraight(
        Vector2 direction,
        float speed,
        float damageAmount,
        string targetTag,
        float lifetime)
    {
        InitializeStraight(
            direction,
            speed,
            damageAmount,
            targetTag,
            lifetime,
            null
        );
    }

    public void InitializeStraight(
        Vector2 direction,
        float speed,
        float damageAmount,
        string targetTag,
        float lifetime,
        Transform projectileOwner)
    {
        damage = damageAmount;
        playerTag = targetTag;

        owner = projectileOwner;

        initialized = true;
        hasHit = false;

        projectileType = ProjectileType.Normal;

        spawnGraceTimer = 0.15f;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            rb.linearVelocity = direction.normalized * speed;
        }

        // Rotate the visual to face the direction it is travelling.
        FaceDirection(direction);

        Destroy(gameObject, lifetime);
    }

    // =========================================================
    // GROUND SHOCKWAVE
    // =========================================================

    public void InitializeGroundWave(
        Vector2 direction,
        float speed,
        float damageAmount,
        string targetTag,
        float lifetime,
        Transform projectileOwner)
    {
        damage = damageAmount;
        playerTag = targetTag;

        owner = projectileOwner;

        initialized = true;
        hasHit = false;

        projectileType = ProjectileType.GroundWave;

        spawnGraceTimer = 0.15f;

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            // ONLY horizontal movement.
            float horizontalDirection = Mathf.Sign(direction.x);

            if (horizontalDirection == 0f)
                horizontalDirection = 1f;

            Vector2 groundDirection =
                new Vector2(horizontalDirection, 0f);

            rb.linearVelocity = groundDirection * speed;

            // Face the direction the shockwave travels.
            FaceDirection(groundDirection);
        }

        Destroy(gameObject, lifetime);
    }

    // =========================================================
    // FALLING ICE
    // =========================================================

    public void InitializeFalling(
    float damageAmount,
    string targetTag,
    float lifetime,
    Transform projectileOwner)
    {
        damage = damageAmount;
        playerTag = targetTag;

        owner = projectileOwner;

        initialized = true;
        hasHit = false;

        projectileType = ProjectileType.Falling;

        spawnGraceTimer = 0.15f;

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.gravityScale = 1f;
            rb.linearVelocity = Vector2.zero;
            rb.freezeRotation = true;
        }

        Destroy(gameObject, lifetime);
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (spawnGraceTimer > 0f)
            spawnGraceTimer -= Time.deltaTime;
    }

    // =========================================================
    // COLLISION
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleCollision(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision.collider);
    }

    private void HandleCollision(Collider2D other)
    {
        if (!initialized || other == null)
            return;

        // -----------------------------------------------------
        // IGNORE FROSTFANG'S OWN COLLIDERS
        // -----------------------------------------------------

        if (owner != null)
        {
            if (other.transform == owner ||
                other.transform.IsChildOf(owner))
            {
                return;
            }
        }

        // -----------------------------------------------------
        // PLAYER HIT
        // -----------------------------------------------------

        Transform root = other.transform.root;

        if (root.CompareTag(playerTag))
        {
            if (hasHit)
                return;

            hasHit = true;

            // Deal damage.
            root.SendMessageUpwards(
                "TakeDamage",
                damage,
                SendMessageOptions.DontRequireReceiver
            );

            Debug.Log(
                "[FrostFangProjectile] PLAYER HIT for " +
                damage +
                " damage."
            );

            // -------------------------------------------------
            // SHOCKWAVE KNOCKBACK
            // -------------------------------------------------

            if (projectileType == ProjectileType.GroundWave)
            {
                ApplyShockwaveKnockback(root);
            }

            Destroy(gameObject);

            return;
        }

        // -----------------------------------------------------
        // ENVIRONMENT
        // -----------------------------------------------------

        if (destroyOnEnvironmentHit)
        {
            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }
    }

    // =========================================================
    // SHOCKWAVE KNOCKBACK
    // =========================================================

    private void ApplyShockwaveKnockback(Transform player)
    {
        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb == null)
        {
            playerRb =
                player.GetComponentInChildren<Rigidbody2D>();
        }

        if (playerRb == null)
        {
            Debug.LogWarning(
                "[FrostFangProjectile] Player has no Rigidbody2D. " +
                "Knockback cannot be applied."
            );

            return;
        }

        // Determine which direction the shockwave is travelling.
        float direction = Mathf.Sign(rb.linearVelocity.x);

        if (direction == 0f)
            direction = 1f;

        Vector2 knockback =
            new Vector2(
                direction * shockwaveKnockback,
                shockwaveUpwardForce
            );

        playerRb.linearVelocity = knockback;

        Debug.Log(
            "[FrostFangProjectile] SHOCKWAVE KNOCKBACK: " +
            knockback
        );
    }

    // =========================================================
    // FACE PROJECTILE TOWARD TRAVEL DIRECTION
    // =========================================================

    private void FaceDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
            return;

        // Ground shockwave:
        // Flip horizontally instead of rotating 180 degrees.
        if (projectileType == ProjectileType.GroundWave)
        {
            Vector3 scale = transform.localScale;

            if (direction.x < 0f)
            {
                scale.x = -Mathf.Abs(scale.x);
            }
            else
            {
                scale.x = Mathf.Abs(scale.x);
            }

            transform.localScale = scale;

            return;
        }

        // Normal projectiles such as the boulder.
        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }
}