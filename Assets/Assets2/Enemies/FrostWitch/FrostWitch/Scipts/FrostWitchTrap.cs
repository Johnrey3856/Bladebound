using UnityEngine;

public class FrostWitchTrap : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private float damage = 25f;

    [Header("Slow")]
    [SerializeField] private float slowDuration = 1.5f;

    [Header("Target")]
    [SerializeField] private string targetTag = "Player";

    [Header("Damage Window")]
    [SerializeField] private float damageWindow = 0.2f;

    [Header("References")]
    [SerializeField] private Collider2D damageCollider;

    private bool damageActivated;
    private bool hasHit;

    private void Awake()
    {
        if (damageCollider == null)
        {
            damageCollider =
                GetComponent<Collider2D>();
        }

        if (damageCollider != null)
        {
            damageCollider.enabled = false;
        }
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    // =========================================================
    // ANIMATION EVENT
    // =========================================================

    public void DealTrapDamage()
    {
        if (damageActivated)
            return;

        damageActivated = true;
        hasHit = false;

        Debug.Log(
            "[Frost Witch Trap] " +
            "DAMAGE FRAME ACTIVATED."
        );

        if (damageCollider != null)
        {
            damageCollider.enabled = true;
        }

        CancelInvoke(nameof(DisableDamageWindow));

        Invoke(
            nameof(DisableDamageWindow),
            damageWindow
        );
    }

    private void DisableDamageWindow()
    {
        if (damageCollider != null)
        {
            damageCollider.enabled = false;
        }

        Destroy(gameObject);
    }

    // =========================================================
    // HIT DETECTION
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        TryDamage(other);
    }

    private void OnTriggerStay2D(
        Collider2D other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider2D other)
    {
        if (!damageActivated)
            return;

        if (hasHit)
            return;

        Transform playerRoot =
            other.transform.root;

        if (!playerRoot.CompareTag(targetTag))
            return;

        // IMPORTANT:
        // Set BEFORE SendMessage to prevent
        // multiple player colliders causing
        // multiple damage instances.
        hasHit = true;

        // -----------------------------------------------------
        // DAMAGE
        // -----------------------------------------------------

        playerRoot.SendMessage(
            "TakeDamage",
            damage,
            SendMessageOptions.DontRequireReceiver
        );

        Debug.Log(
            $"[Frost Witch Trap] " +
            $"Dealt {damage} damage."
        );

        // -----------------------------------------------------
        // SLOW
        // -----------------------------------------------------

        playerRoot.SendMessage(
            "ApplySlow",
            slowDuration,
            SendMessageOptions.DontRequireReceiver
        );

        Debug.Log(
            $"[Frost Witch Trap] " +
            $"Requested slow for {slowDuration} seconds."
        );
    }
}