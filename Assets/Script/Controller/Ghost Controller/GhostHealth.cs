using System.Collections;
using UnityEngine;

public class GhostHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 50;

    public int CurrentHealth => currentHealth;

    [Header("Damage Flash")]
    public float damageFlashDuration = 0.08f;

    [Header("References")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public Rigidbody2D rb;
    public Collider2D ghostCollider;
    public GhostAI ghostAI;

    private int currentHealth;
    private bool isDead;

    private Color originalColor;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (spriteRenderer == null)
            spriteRenderer =
                GetComponent<SpriteRenderer>();

        if (animator == null)
            animator =
                GetComponent<Animator>();

        if (rb == null)
            rb =
                GetComponent<Rigidbody2D>();

        if (ghostCollider == null)
            ghostCollider =
                GetComponent<Collider2D>();

        if (ghostAI == null)
            ghostAI =
                GetComponent<GhostAI>();

        if (spriteRenderer != null)
        {
            originalColor =
                spriteRenderer.color;
        }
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

        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );

        Debug.Log(
            "GHOST TOOK " +
            damage +
            " DAMAGE! HP = " +
            currentHealth +
            "/" +
            maxHealth
        );

        // =====================================================
        // HURT ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            // (hurt animation removed - enemies keep acting when they are hit)
        }

        // =====================================================
        // RED FLASH
        // =====================================================

        StartCoroutine(
            FlashRed()
        );

        // =====================================================
        // DEATH
        // =====================================================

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

        spriteRenderer.color =
            Color.red;

        yield return new WaitForSeconds(
            damageFlashDuration
        );

        if (!isDead)
        {
            spriteRenderer.color =
                originalColor;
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

        Debug.Log(
            "GHOST DIED!"
        );

        // =====================================================
        // STOP AI
        // =====================================================

        if (ghostAI != null)
        {
            ghostAI.StopAI();

            ghostAI.enabled = false;
        }

        // =====================================================
        // STOP MOVEMENT
        // =====================================================

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.bodyType =
                RigidbodyType2D.Kinematic;
        }

        // =====================================================
        // DISABLE COLLIDER
        // =====================================================

        if (ghostCollider != null)
        {
            ghostCollider.enabled =
                false;
        }

        // =====================================================
        // DEATH ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Hurt");
            animator.ResetTrigger("Dash");

            animator.SetTrigger("Die");
        }

        // =====================================================
        // DESTROY AFTER DEATH
        // =====================================================

        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }

    // =========================================================
    // HEALTH PERCENTAGE
    // =========================================================

    public float GetHealthPercentage()
    {
        if (maxHealth <= 0)
            return 0f;

        return (float)currentHealth /
               maxHealth;
    }

    // =========================================================
    // DEAD CHECK
    // =========================================================

    public bool IsDead()
    {
        return isDead;
    }
}