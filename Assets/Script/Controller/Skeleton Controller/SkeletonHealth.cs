using System.Collections;
using UnityEngine;

public class SkeletonHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 40;

    public int CurrentHealth => currentHealth;

    [Header("Hit Flash")]
    public float flashDuration = 0.08f;

    [Header("References")]
    public Animator animator;
    public Rigidbody2D rb;
    public Collider2D skeletonCollider;
    public SkeletonAI skeletonAI;
    public SpriteRenderer spriteRenderer;

    private int currentHealth;
    private bool isDead;

    private Color originalColor;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (animator == null)
            animator = GetComponent<Animator>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (skeletonCollider == null)
            skeletonCollider = GetComponent<Collider2D>();

        if (skeletonAI == null)
            skeletonAI = GetComponent<SkeletonAI>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    // =========================================================
    // TAKE DAMAGE
    // =========================================================

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        if (damage <= 0)
            return;

        currentHealth -= damage;

        currentHealth = Mathf.Clamp(
            currentHealth,
            0,
            maxHealth
        );

        Debug.Log(
            "SKELETON HIT! HP = " +
            currentHealth +
            "/" +
            maxHealth
        );

        // -----------------------------------------------------
        // RED FLASH
        // -----------------------------------------------------

        StartCoroutine(FlashRed());

        // -----------------------------------------------------
        // HURT ANIMATION
        // -----------------------------------------------------

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");
            // (hurt animation removed - enemies keep acting when they are hit)
        }

        // -----------------------------------------------------
        // DEATH
        // -----------------------------------------------------

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // =========================================================
    // RED FLASH
    // =========================================================

    private IEnumerator FlashRed()
    {
        if (spriteRenderer == null)
            yield break;

        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(
            flashDuration
        );

        if (!isDead)
        {
            spriteRenderer.color = originalColor;
        }
    }

    // =========================================================
    // DEATH
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        currentHealth = 0;

        Debug.Log("SKELETON DIED!");

        // Stop AI
        if (skeletonAI != null)
        {
            skeletonAI.enabled = false;
        }

        // Stop movement
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // Disable collider
        if (skeletonCollider != null)
        {
            skeletonCollider.enabled = false;
        }

        // Death animation
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Hurt");

            animator.SetTrigger("Die");
        }

        // Destroy after death animation
        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }

    // =========================================================
    // HEALTH %
    // =========================================================

    public float GetHealthPercentage()
    {
        if (maxHealth <= 0)
            return 0f;

        return (float)currentHealth / maxHealth;
    }

    // =========================================================
    // DEAD CHECK
    // =========================================================

    public bool IsDead()
    {
        return isDead;
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            0.5f
        );
    }
}