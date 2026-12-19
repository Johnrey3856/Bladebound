using System.Collections;
using UnityEngine;

public class GoblinHealth : MonoBehaviour
{
    // =========================================================
    // HEALTH
    // =========================================================

    [Header("Goblin Health")]
    [SerializeField] private int maxHealth = 100;

    public int CurrentHealth => currentHealth;

    // FIX:
    // This now returns the actual maxHealth value.
    public int MaxHealth => maxHealth;

    private int currentHealth;

    private bool dead;


    // =========================================================
    // HIT FLASH
    // =========================================================

    [Header("Hit Flash")]
    [SerializeField] private float hitFlashDuration = 0.08f;

    private SpriteRenderer spriteRenderer;

    private Color originalColor;


    // =========================================================
    // REFERENCES
    // =========================================================

    private GoblinEnemy goblinAI;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        // Start with full health
        currentHealth = maxHealth;


        goblinAI =
            GetComponent<GoblinEnemy>();


        spriteRenderer =
            GetComponentInChildren<SpriteRenderer>();


        if (spriteRenderer != null)
        {
            originalColor =
                spriteRenderer.color;
        }


        if (goblinAI == null)
        {
            Debug.LogError(
                "GoblinHealth: GoblinEnemy is missing!"
            );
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
        if (dead)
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
            "GOBLIN HIT! HP = " +
            currentHealth +
            "/" +
            maxHealth
        );


        // =====================================================
        // HIT FLASH
        // =====================================================

        StartCoroutine(
            HitFlash()
        );


        // =====================================================
        // HURT
        // =====================================================

        if (goblinAI != null)
        {
            goblinAI.Hurt();
        }


        // =====================================================
        // DEATH
        // =====================================================

        if (currentHealth <= 0)
        {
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


        spriteRenderer.color =
            Color.red;


        yield return new WaitForSeconds(
            hitFlashDuration
        );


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
            "GOBLIN DIED!"
        );


        // Let GoblinEnemy handle
        // death animation,
        // physics and destruction.

        if (goblinAI != null)
        {
            goblinAI.Die();
        }
        else
        {
            EnemyCorpse.Leave(gameObject);   // the body stays on the platform
        }
    }
}