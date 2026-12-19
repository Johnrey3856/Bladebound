using System;
using System.Collections;
using UnityEngine;

public class SlimeHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 30;

    // Current health can be read by the HealthBar
    public int CurrentHealth => currentHealth;

    private int currentHealth;
    private bool isDead;
    private bool isHurt;

    [Header("References")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public Collider2D slimeCollider;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (slimeCollider == null)
            slimeCollider = GetComponent<Collider2D>();
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        currentHealth -= damage;

        // Prevent health from going below 0
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log(
            "SLIME TOOK DAMAGE! HP: " +
            currentHealth
        );

        // Check if dead
        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // Play hurt effect
        StartCoroutine(FlashRed());

        // Play hurt animation
        if (animator != null)
        {
            animator.ResetTrigger("hurt");
            // (hurt animation removed - enemies keep acting when they are hit)
        }
    }

    private IEnumerator FlashRed()
    {
        if (spriteRenderer == null)
            yield break;

        Color originalColor = spriteRenderer.color;

        // Turn red
        spriteRenderer.color = Color.red;

        // How long the red flash lasts
        yield return new WaitForSeconds(0.08f);

        // Return to normal color
        spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("SLIME DIED!");

        // Play death animation
        if (animator != null)
        {
            animator.ResetTrigger("hurt");
            animator.SetTrigger("dead");
        }

        // Disable collider
        if (slimeCollider != null)
            slimeCollider.enabled = false;

        // Disable AI
        SlimeEnemyAI ai = GetComponent<SlimeEnemyAI>();

        if (ai != null)
        {
            ai.StopAI();
            ai.enabled = false;
        }

        // Destroy after death animation
        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }

    internal bool IsDead()
    {
        return isDead;
    }
}