using UnityEngine;

public class FrostWitchHitbox : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private float damage = 20f;

    [Header("Target")]
    [SerializeField] private string targetTag = "Player";

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 0.7f;
    [SerializeField] private bool destroyAfterLifetime = true;

    [Header("Knockback")]
    [SerializeField] private bool useKnockback = false;
    [SerializeField] private float knockbackForce = 8f;
    [SerializeField] private float upwardForce = 1.5f;

    private bool hasHit;
    private Collider2D hitboxCollider;

    private void Awake()
    {
        hitboxCollider = GetComponent<Collider2D>();

        if (hitboxCollider == null)
        {
            Debug.LogError(
                $"[Frost Witch Hitbox] {gameObject.name} has no Collider2D."
            );
        }
    }

    private void OnEnable()
    {
        hasHit = false;

        if (destroyAfterLifetime)
        {
            CancelInvoke(nameof(DestroySelf));
            Invoke(nameof(DestroySelf), lifetime);
        }
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHit(other);
    }

    private void TryHit(Collider2D other)
    {
        if (hasHit)
            return;

        if (other == null)
            return;

        Transform targetRoot = other.transform.root;

        Debug.Log(
            $"[Frost Witch Hitbox] Detected: {other.name} | " +
            $"Root: {targetRoot.name} | " +
            $"Tag: {targetRoot.tag}"
        );

        if (!targetRoot.CompareTag(targetTag))
            return;

        ApplyHit(targetRoot);
    }

    // =========================================================
    // FROST NOVA DIRECT HIT
    // =========================================================

    public void ActivateNovaHit()
    {
        hasHit = false;

        if (hitboxCollider == null)
        {
            Debug.LogError(
                "[Frost Witch Hitbox] " +
                "Nova collider is missing."
            );

            return;
        }

        Debug.Log(
            "[Frost Witch Hitbox] Checking Frost Nova area..."
        );

        Collider2D[] targets =
            Physics2D.OverlapCircleAll(
                hitboxCollider.bounds.center,
                hitboxCollider.bounds.extents.x
            );

        foreach (Collider2D target in targets)
        {
            if (target == null)
                continue;

            Transform targetRoot =
                target.transform.root;

            Debug.Log(
                $"[Frost Witch Hitbox] " +
                $"Nova detected: {target.name} | " +
                $"Root: {targetRoot.name} | " +
                $"Tag: {targetRoot.tag}"
            );

            if (!targetRoot.CompareTag(targetTag))
                continue;

            ApplyHit(targetRoot);
            break;
        }
    }

    private void ApplyHit(Transform targetRoot)
    {
        if (hasHit)
            return;

        hasHit = true;

        targetRoot.SendMessage(
            "TakeDamage",
            damage,
            SendMessageOptions.DontRequireReceiver
        );

        Debug.Log(
            $"[Frost Witch Hitbox] " +
            $"{gameObject.name} dealt {damage} damage."
        );

        if (useKnockback)
        {
            ApplyKnockback(targetRoot);
        }
    }

    private void ApplyKnockback(Transform player)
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
                "[Frost Witch Hitbox] " +
                "Player has no Rigidbody2D."
            );

            return;
        }

        Transform witch = transform.root;

        Vector2 direction =
            player.position -
            witch.position;

        float horizontalDirection =
            Mathf.Sign(direction.x);

        if (horizontalDirection == 0f)
            horizontalDirection = 1f;

        Vector2 force =
            new Vector2(
                horizontalDirection * knockbackForce,
                upwardForce
            );

        // Clear existing horizontal velocity
        playerRb.linearVelocity =
            new Vector2(
                0f,
                playerRb.linearVelocity.y
            );

        playerRb.AddForce(
            force,
            ForceMode2D.Impulse
        );

        Debug.Log(
            $"[Frost Witch] Frost Nova knocked player."
        );
    }

    private void DestroySelf()
    {
        Destroy(gameObject);
    }
}