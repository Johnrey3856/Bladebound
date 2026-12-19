using System.Collections;
using UnityEngine;

public class SpiderHealth : MonoBehaviour
{
    // =========================================================
    // HEALTH
    // =========================================================

    [Header("Health")]
    public int maxHealth = 50;

    public int CurrentHealth => currentHealth;

    // Used by SpiderHealthBar
    public int MaxHealth => maxHealth;

    private int currentHealth;

    private bool dead;


    // =========================================================
    // HIT FLASH
    // =========================================================

    [Header("Hit Flash")]
    [SerializeField] private float hitFlashDuration = 0.08f;


    // =========================================================
    // REFERENCES
    // =========================================================

    private SpiderAI spiderAI;

    private SpriteRenderer spriteRenderer;

    private Color originalColor;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        // Start with full health
        currentHealth = maxHealth;


        // Get SpiderAI
        spiderAI =
            GetComponent<SpiderAI>();


        if (spiderAI == null)
        {
            Debug.LogError(
                "SpiderHealth: SpiderAI is missing!"
            );
        }


        // Get SpriteRenderer
        // GetComponentInChildren also works if
        // the SpriteRenderer is on a child object.
        spriteRenderer =
            GetComponentInChildren<SpriteRenderer>();


        if (spriteRenderer != null)
        {
            originalColor =
                spriteRenderer.color;
        }
    }


    // =========================================================
    // TAKE DAMAGE
    // =========================================================

    public void TakeDamage(
        int damage,
        Vector2 hitDirection
    )
    {
        // Already dead
        if (dead)
            return;


        // Invalid damage
        if (damage <= 0)
            return;


        // Reduce HP
        currentHealth -= damage;


        // Prevent negative HP
        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );


        Debug.Log(
            "SPIDER HIT! HP = "
            + currentHealth
            + "/"
            + maxHealth
        );


        // -----------------------------------------------------
        // HURT ANIMATION
        // -----------------------------------------------------

        if (spiderAI != null)
        {
            spiderAI.Hurt();
        }


        // -----------------------------------------------------
        // RED FLASH
        // -----------------------------------------------------

        StartCoroutine(
            HitFlash()
        );


        // -----------------------------------------------------
        // DEATH
        // -----------------------------------------------------

        if (currentHealth <= 0)
        {
            currentHealth = 0;

            Die();
        }
    }


    // =========================================================
    // HIT FLASH
    // =========================================================

    private IEnumerator HitFlash()
    {
        if (spriteRenderer == null)
            yield break;


        // Turn red
        spriteRenderer.color =
            Color.red;


        // Wait
        yield return new WaitForSeconds(
            hitFlashDuration
        );


        // Restore color
        if (!dead)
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
        if (dead)
            return;


        dead = true;

        currentHealth = 0;


        Debug.Log(
            "SPIDER DIED!"
        );


        // Restore color
        if (spriteRenderer != null)
        {
            spriteRenderer.color =
                originalColor;
        }


        // -----------------------------------------------------
        // CONNECT TO SPIDER AI
        // -----------------------------------------------------

        if (spiderAI != null)
        {
            spiderAI.Die();
        }
        else
        {
            EnemyCorpse.Leave(gameObject);   // the body stays on the platform
        }
    }
}