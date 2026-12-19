using UnityEngine;

public class FrostWolfAI : MonoBehaviour
{
    // ============================================================
    // STATES
    // ============================================================

    private enum WolfState
    {
        Idle,
        Chasing,
        Attacking,
        Hurt,
        Dead
    }

    private enum AttackType
    {
        None,
        Bite,
        Pounce,
        Howl
    }

    // ============================================================
    // COMPONENTS
    // ============================================================

    [Header("Components")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private FrostWolfAnimationEvents animationEvents;

    // ============================================================
    // PLAYER
    // ============================================================

    [Header("Player Detection")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private string playerTag = "Player";

    private Transform player;

    // ============================================================
    // MOVEMENT
    // ============================================================

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;

    // ============================================================
    // HEALTH
    // ============================================================

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    private float currentHealth;

    // ============================================================
    // BITE
    // ============================================================

    [Header("Frost Bite")]
    [SerializeField] private float biteRange = 1.5f;
    [SerializeField] private float biteDamage = 15f;
    [SerializeField] private float biteCooldown = 1.5f;

    private float biteCooldownTimer;

    // ============================================================
    // POUNCE
    // ============================================================

    [Header("Frost Pounce")]
    [SerializeField] private float pounceRange = 6f;
    [SerializeField] private float pounceDamage = 25f;
    [SerializeField] private float pounceCooldown = 5f;
    [SerializeField] private float pounceSpeed = 8f;

    private float pounceCooldownTimer;

    // ============================================================
    // HOWL
    // ============================================================

    [Header("Frost Howl")]
    [SerializeField] private float howlRange = 2.5f;
    [SerializeField] private float howlDamage = 10f;
    [SerializeField] private float howlCooldown = 7f;

    [Header("Howl Knockback")]
    [SerializeField] private float howlKnockbackForce = 8f;
    [SerializeField] private float howlUpwardForce = 2f;

    private float howlCooldownTimer;

    // ============================================================
    // HITBOXES
    // ============================================================

    [Header("Attack Hitboxes")]
    [SerializeField] private GameObject biteHitbox;
    [SerializeField] private GameObject pounceHitbox;
    [SerializeField] private GameObject howlHitbox;

    // ============================================================
    // STATE
    // ============================================================

    private WolfState currentState = WolfState.Idle;
    private AttackType currentAttack = AttackType.None;

    private bool attacking;
    private bool hurt;
    private bool dead;
    private bool pouncing;

    // ============================================================
    // START
    // ============================================================

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            Transform graphics = transform.Find("FrostWolf Graphics");

            if (graphics != null)
                animator = graphics.GetComponent<Animator>();
        }

        currentHealth = maxHealth;

        DisableAttackHitboxes();

        Debug.Log(
            "[FrostWolf] Initialized. HP: " +
            currentHealth +
            "/" +
            maxHealth
        );
    }

    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (dead)
            return;

        UpdateCooldowns();

        FindPlayer();

        if (hurt)
            return;

        if (attacking)
            return;

        if (player == null)
        {
            currentState = WolfState.Idle;

            StopMovement();

            return;
        }

        float distance =
            Vector2.Distance(transform.position, player.position);

        // Attack ranges are measured between the two BODIES (edge to edge),
        // not between their pivot points. The wolf is big and its pivot is high,
        // so pivot distance made every attack out of range.
        float gap = DistanceToPlayer();

        // --------------------------------------------------------
        // OUTSIDE DETECTION RANGE
        // --------------------------------------------------------

        if (distance > detectionRange)
        {
            currentState = WolfState.Idle;

            StopMovement();

            return;
        }

        // --------------------------------------------------------
        // HOWL
        // --------------------------------------------------------

        if (gap <= howlRange &&
            howlCooldownTimer <= 0f)
        {
            StartHowl();

            return;
        }

        // --------------------------------------------------------
        // BITE
        // --------------------------------------------------------

        if (gap <= biteRange &&
            biteCooldownTimer <= 0f)
        {
            StartBite();

            return;
        }

        // --------------------------------------------------------
        // POUNCE
        // --------------------------------------------------------

        if (gap <= pounceRange &&
            pounceCooldownTimer <= 0f)
        {
            StartPounce();

            return;
        }

        // --------------------------------------------------------
        // CHASE
        // --------------------------------------------------------

        ChasePlayer();
    }

    // ============================================================
    // COOLDOWNS
    // ============================================================

    private void UpdateCooldowns()
    {
        if (biteCooldownTimer > 0f)
            biteCooldownTimer -= Time.deltaTime;

        if (pounceCooldownTimer > 0f)
            pounceCooldownTimer -= Time.deltaTime;

        if (howlCooldownTimer > 0f)
            howlCooldownTimer -= Time.deltaTime;
    }

    // ============================================================
    // FIND PLAYER
    // ============================================================

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag(playerTag);

        if (playerObject == null)
        {
            player = null;
            return;
        }

        if (player != playerObject.transform)
        {
            player = playerObject.transform;

            Debug.Log(
                "[FrostWolf] Player found."
            );
        }
    }

    // ============================================================
    // CHASE
    // ============================================================

    private void ChasePlayer()
    {
        if (player == null)
            return;

        currentState = WolfState.Chasing;

        FacePlayer();

        Vector2 direction =
            (player.position - transform.position).normalized;

        rb.linearVelocity =
            new Vector2(
                direction.x * moveSpeed,
                rb.linearVelocity.y
            );

        if (animator != null)
            animator.SetBool("IsMoving", true);
    }

    // ============================================================
    // FACE PLAYER
    // ============================================================

    private void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 scale = transform.localScale;

        if (player.position.x < transform.position.x)
        {
            scale.x = -Mathf.Abs(scale.x);
        }
        else
        {
            scale.x = Mathf.Abs(scale.x);
        }

        transform.localScale = scale;
    }

    // ============================================================
    // BITE
    // ============================================================

    private void StartBite()
    {
        if (dead || hurt || attacking)
            return;

        attacking = true;
        currentAttack = AttackType.Bite;
        currentState = WolfState.Attacking;

        biteCooldownTimer = biteCooldown;

        StopMovement();

        FacePlayer();

        animator.SetTrigger("AttackBite");

        Debug.Log(
            "[FrostWolf] BITE started."
        );
    }

    // Called by FrostWolfAnimationEvents
    public void PerformBiteHit()
    {
        if (dead)
            return;

        Debug.Log(
            "[FrostWolf] BITE impact."
        );

        if (player == null)
            return;

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        if (DistanceToPlayer() > biteRange + 0.5f)
        {
            Debug.Log(
                "[FrostWolf] BITE missed."
            );

            return;
        }

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health == null)
        {
            Debug.LogWarning(
                "[FrostWolf] Player has no PlayerHealth."
            );

            return;
        }

        health.TakeDamage(biteDamage);

        Debug.Log(
            "[FrostWolf] BITE DAMAGE: " +
            biteDamage
        );
    }

    // ============================================================
    // POUNCE
    // ============================================================

    private void StartPounce()
    {
        if (dead || hurt || attacking)
            return;

        attacking = true;
        pouncing = true;
        currentAttack = AttackType.Pounce;
        currentState = WolfState.Attacking;

        pounceCooldownTimer = pounceCooldown;

        StopMovement();

        FacePlayer();

        animator.SetTrigger("AttackPounce");

        Debug.Log(
            "[FrostWolf] POUNCE started."
        );
    }

    // Called by Animation Event
    public void StartPounceMovement()
    {
        if (dead || !pouncing)
            return;

        if (player == null)
            return;

        FacePlayer();

        float direction =
            Mathf.Sign(
                player.position.x -
                transform.position.x
            );

        rb.linearVelocity =
            new Vector2(
                direction * pounceSpeed,
                rb.linearVelocity.y
            );

        Debug.Log(
            "[FrostWolf] POUNCE launched."
        );
    }

    // Called by Animation Event
    public void PerformPounceHit()
    {
        if (dead)
            return;

        Debug.Log(
            "[FrostWolf] POUNCE impact."
        );

        if (player == null)
            return;

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        if (DistanceToPlayer() > 1.5f)
        {
            Debug.Log(
                "[FrostWolf] POUNCE missed."
            );

            return;
        }

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health == null)
        {
            Debug.LogWarning(
                "[FrostWolf] Player has no PlayerHealth."
            );

            return;
        }

        health.TakeDamage(pounceDamage);

        Debug.Log(
            "[FrostWolf] POUNCE DAMAGE: " +
            pounceDamage
        );
    }

    // Called by Animation Event
    public void StopPounceMovement()
    {
        if (!pouncing)
            return;

        pouncing = false;

        StopMovement();

        Debug.Log(
            "[FrostWolf] POUNCE movement stopped."
        );
    }

    // ============================================================
    // HOWL
    // ============================================================

    private void StartHowl()
    {
        if (dead || hurt || attacking)
            return;

        attacking = true;
        currentAttack = AttackType.Howl;
        currentState = WolfState.Attacking;

        howlCooldownTimer = howlCooldown;

        StopMovement();

        FacePlayer();

        animator.SetTrigger("AttackHowl");

        Debug.Log(
            "[FrostWolf] HOWL started."
        );
    }

    // Called by Animation Event
    public void PerformHowlBlast()
    {
        if (dead)
            return;

        Debug.Log(
            "[FrostWolf] HOWL BLAST."
        );

        if (player == null)
            return;

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        if (DistanceToPlayer() > howlRange)
        {
            Debug.Log(
                "[FrostWolf] HOWL MISSED."
            );

            return;
        }

        PlayerHealth health =
            player.GetComponent<PlayerHealth>();

        if (health == null)
        {
            Debug.LogWarning(
                "[FrostWolf] Player has no PlayerHealth."
            );

            return;
        }

        health.TakeDamage(howlDamage);

        Debug.Log(
            "[FrostWolf] HOWL DAMAGE: " +
            howlDamage
        );

        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            Vector2 direction =
                (
                    player.position -
                    transform.position
                ).normalized;

            Vector2 knockback =
                new Vector2(
                    direction.x * howlKnockbackForce,
                    howlUpwardForce
                );

            PlayerController controller =
                player.GetComponent<PlayerController>();

            if (controller != null)
            {
                controller.ApplyKnockback(knockback, 0.25f);
            }
            else
            {
                playerRb.AddForce(knockback, ForceMode2D.Impulse);
            }

            Debug.Log(
                "[FrostWolf] HOWL KNOCKBACK: " +
                knockback
            );
        }
    }

    // ============================================================
    // ANIMATION FINISH
    // ============================================================

    // Called by Animation Event
    public void FinishAttack()
    {
        if (dead)
            return;

        attacking = false;
        pouncing = false;
        currentAttack = AttackType.None;

        StopMovement();

        Debug.Log(
            "[FrostWolf] Attack animation finished."
        );
    }

    // ============================================================
    // DAMAGE / HURT
    // ============================================================

    public void TakeDamage(float damage)
    {
        if (dead)
            return;

        if (hurt)
            return;

        Debug.Log(
            "[FrostWolf] RECEIVED DAMAGE REQUEST: " +
            damage
        );

        currentHealth -= damage;

        if (currentHealth < 0f)
            currentHealth = 0f;

        Debug.Log(
            "[FrostWolf] DAMAGE RECEIVED: " +
            damage +
            " | HP NOW: " +
            currentHealth +
            "/" +
            maxHealth
        );

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        hurt = true;
        attacking = false;
        pouncing = false;

        currentState = WolfState.Hurt;
        currentAttack = AttackType.None;

        StopMovement();

        animator.SetTrigger("Hurt");
    }

    // Called by Animation Event
    public void FinishHurt()
    {
        if (dead)
            return;

        hurt = false;
        attacking = false;
        pouncing = false;

        currentState = WolfState.Idle;

        StopMovement();

        Debug.Log(
            "[FrostWolf] Hurt animation finished. AI resumed."
        );
    }

    // ============================================================
    // DEATH
    // ============================================================

    private void Die()
    {
        if (dead)
            return;

        dead = true;

        hurt = false;
        attacking = false;
        pouncing = false;

        currentState = WolfState.Dead;
        currentAttack = AttackType.None;

        StopMovement();

        DisableAttackHitboxes();

        animator.SetTrigger("Death");

        Debug.Log(
            "[FrostWolf] DEAD."
        );
    }

    // ============================================================
    // MOVEMENT
    // ============================================================

    private void StopMovement()
    {
        if (animator != null)
            animator.SetBool("IsMoving", false);

        if (rb == null)
            return;

        rb.linearVelocity =
            new Vector2(
                0f,
                rb.linearVelocity.y
            );
    }

    // ============================================================
    // HITBOX CONTROL
    // ============================================================

    public void EnableBiteHitbox()
    {
        if (biteHitbox != null)
            biteHitbox.SetActive(true);
    }

    public void DisableBiteHitbox()
    {
        if (biteHitbox != null)
            biteHitbox.SetActive(false);
    }

    public void EnablePounceHitbox()
    {
        if (pounceHitbox != null)
            pounceHitbox.SetActive(true);
    }

    public void DisablePounceHitbox()
    {
        if (pounceHitbox != null)
            pounceHitbox.SetActive(false);
    }

    private void DisableAttackHitboxes()
    {
        if (biteHitbox != null)
            biteHitbox.SetActive(false);

        if (pounceHitbox != null)
            pounceHitbox.SetActive(false);

        // Howl stays active permanently.
    }

    // ============================================================
    // GETTERS
    // ============================================================

    // ============================================================
    // DISTANCE BETWEEN THE BODIES (edge to edge, 0 when touching)
    // ============================================================

    private Collider2D bodyCollider;
    private Collider2D playerCollider;

    private float DistanceToPlayer()
    {
        if (player == null)
            return float.MaxValue;

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();

        if (playerCollider == null || playerCollider.transform != player)
            playerCollider = player.GetComponent<Collider2D>();

        if (bodyCollider != null && playerCollider != null)
        {
            ColliderDistance2D d = bodyCollider.Distance(playerCollider);

            if (d.isValid)
                return Mathf.Max(0f, d.distance);
        }

        // fallback if a collider is missing
        return Vector2.Distance(transform.position, player.position);
    }

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }
}