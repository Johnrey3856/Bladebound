using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// =============================================================
// PLAYER HEALTH  (standard)
//
// - Health goes down with TakeDamage and up with Heal
// - After a hit you are briefly immune and blink, so several hits
//   in the same instant can not stack up
// - Hurt animation / sound / red flash on every hit
// - Death stops the player, shows the death screen and pauses time
// - Falling below fallLimit is instant death
// - Other scripts can listen to OnHealthChanged / OnDied
//
// Damage can arrive as int or float, so enemies that use
// SendMessage("TakeDamage", float) work as well.
// =============================================================

public class PlayerHealth : MonoBehaviour
{
    // =========================================================
    // SETTINGS
    // =========================================================

    [Header("Health")]
    public int maxHealth = 100;

    [Header("Hit Reaction")]
    public float damageFlashDuration = 0.08f;

    [Tooltip("Seconds of immunity (with blinking) after being hit.")]
    public float invincibilityDuration = 0.4f;

    [Header("Fall Death")]
    public float fallLimit = -15f;

    [Header("References")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public Rigidbody2D rb;
    public PlayerController playerController;

    [Header("Death Screen")]
    public GameObject deathScreen;

    // =========================================================
    // EVENTS  (current health, max health)
    // =========================================================

    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    // =========================================================
    // STATE
    // =========================================================

    public int CurrentHealth => currentHealth;

    private int currentHealth;
    private bool isDead;

    // Switched on/off by other scripts (cutscenes, power-ups...)
    private bool isInvincible;

    // Automatic immunity right after a hit
    private bool isHitInvincible;

    private Color originalColor = Color.white;
    private Coroutine hitRoutine;

    private const float BlinkInterval = 0.08f;

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        if (deathScreen != null)
            deathScreen.SetActive(false);

        // Make sure game time is normal (it is 0 after a death)
        Time.timeScale = 1f;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Update()
    {
        if (!isDead && transform.position.y <= fallLimit)
            DieFromFall();
    }

    // =========================================================
    // TAKE DAMAGE
    // =========================================================

    public void TakeDamage(float rawDamage)
    {
        if (isDead || isInvincible || isHitInvincible)
            return;

        // a raised shield takes most of the hit
        PlayerGuard guard = GetComponent<PlayerGuard>();
        bool guarded = guard != null && guard.IsGuarding;

        if (guarded)
        {
            rawDamage = guard.Absorb(rawDamage);

            if (rawDamage <= 0f)
            {
                StartCoroutine(GuardImmunity());
                return;
            }
        }

        // Round up so a small hit (0.4) never counts as zero
        int damage = Mathf.CeilToInt(rawDamage);

        if (damage <= 0)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0);

        Debug.Log("WARRIOR HIT! HP = " + currentHealth + "/" + maxHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (guarded)
        {
            StartCoroutine(GuardImmunity());
            return;
        }

        // ---------- hurt feedback ----------
        if (animator != null)
            animator.SetTrigger("hurt");

        // Getting hit interrupts a swing in progress
        if (playerController != null)
            playerController.CancelAttack();

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayHurt();

        if (hitRoutine != null)
            StopCoroutine(hitRoutine);

        hitRoutine = StartCoroutine(HitFeedback());
    }

    // short immunity after a blocked hit (no flash, no hurt animation)
    private IEnumerator GuardImmunity()
    {
        isHitInvincible = true;
        yield return new WaitForSeconds(0.25f);
        isHitInvincible = false;
    }

    // Red flash, then blink while immune
    private IEnumerator HitFeedback()
    {
        isHitInvincible = true;

        if (spriteRenderer != null)
            spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(damageFlashDuration);

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;

        float elapsed = damageFlashDuration;
        bool visible = true;

        while (elapsed < invincibilityDuration)
        {
            visible = !visible;

            if (spriteRenderer != null)
                spriteRenderer.enabled = visible;

            yield return new WaitForSeconds(BlinkInterval);

            elapsed += BlinkInterval;
        }

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;

        isHitInvincible = false;
        hitRoutine = null;
    }

    // =========================================================
    // HEALING
    // =========================================================

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        if (currentHealth >= maxHealth)
            return;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        Debug.Log("HEALED! HP = " + currentHealth + "/" + maxHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void FullHeal()
    {
        if (isDead)
            return;

        currentHealth = maxHealth;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // =========================================================
    // DEATH
    // =========================================================

    private void DieFromFall()
    {
        if (isDead)
            return;

        Debug.Log("WARRIOR FELL!");

        diedByFall = true;

        currentHealth = 0;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Die();
    }

private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0;

        Debug.Log("WARRIOR DIED!");

        // Stop the hit blink and make sure the sprite is visible
        if (hitRoutine != null)
        {
            StopCoroutine(hitRoutine);
            hitRoutine = null;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = originalColor;
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayDeath();

        // Stop player control and movement
        if (playerController != null)
        {
            // end any swing in progress so no attack animation can fire after death
            playerController.CancelAttack();
            playerController.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // The death animation plays while the game keeps running; time stops later, with the death screen
        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.ResetTrigger("hurt");
            animator.SetTrigger("dead");
        }

        OnDied?.Invoke();

        // the warrior is dead: every enemy stops attacking
        EnemyFreeze.StopAll();

        StartCoroutine(ShowDeathScreenAfterAnimation());
    }

    // the death animation is shown for 3 seconds, then the death screen appears
    public float deathAnimationTime = 3f;

    // falling into the void shows the death screen at once (no animation to watch)
    private bool diedByFall;

    private IEnumerator ShowDeathScreenAfterAnimation()
    {
        if (!diedByFall)
            yield return new WaitForSecondsRealtime(deathAnimationTime);

        if (deathScreen != null)
            deathScreen.SetActive(true);
        else
            Debug.LogWarning("[PlayerHealth] Death Screen is NOT assigned!");

        Time.timeScale = 0f;
    }

    // =========================================================
    // MENU BUTTONS
    // =========================================================

    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // =========================================================
    // HELPERS
    // =========================================================

    public void SetInvincible(bool value)
    {
        isInvincible = value;
    }

    public float GetHealthPercentage()
    {
        return maxHealth <= 0 ? 0f : (float)currentHealth / maxHealth;
    }

    public bool IsDead()
    {
        return isDead;
    }
}