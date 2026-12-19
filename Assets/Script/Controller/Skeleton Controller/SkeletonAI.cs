using System.Collections;
using UnityEngine;

public class SkeletonAI : MonoBehaviour
{
    // =========================================================
    // PLAYER
    // =========================================================

    [Header("Player")]
    [SerializeField] private Transform player;


    // =========================================================
    // HEALTH
    // =========================================================

    [Header("Health")]
    [SerializeField] private int maxHealth = 40;

    public int CurrentHealth => currentHealth;

    private int currentHealth;
    private bool isDead;


    // =========================================================
    // MOVEMENT
    // =========================================================

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.2f;

    [SerializeField] private float detectionRange = 7f;

    // Distance where skeleton stops approaching
    [SerializeField] private float stopDistance = 1.3f;


    // =========================================================
    // ATTACK
    // =========================================================

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.6f;

    [SerializeField] private int attackDamage = 10;

    [SerializeField] private float attackCooldown = 2f;

    // How long the attack animation/action lasts
    [SerializeField] private float attackDuration = 0.65f;

    [Tooltip("When during the swing (0-1) the sword actually hits. The slash frame is at about 56%.")]
    [SerializeField, Range(0.1f, 0.9f)] private float attackHitPoint = 0.56f;

    private bool impactResolved;


    // =========================================================
    // HIT FLASH
    // =========================================================

    [Header("Hit Flash")]
    [SerializeField] private float hitFlashDuration = 0.08f;


    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("References")]
    [SerializeField] private Animator animator;

    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private Rigidbody2D rb;

    [SerializeField] private Collider2D skeletonCollider;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private float attackCooldownTimer;

    private float attackTimer;

    private bool isAttacking;

    private bool hasDealtDamage;

    private Color originalColor;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        currentHealth = maxHealth;

        // Automatically find components if they aren't assigned
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (skeletonCollider == null)
            skeletonCollider = GetComponent<Collider2D>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        FindPlayer();
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead)
            return;

        // Find player if we don't currently have one
        if (player == null)
        {
            FindPlayer();
            return;
        }

        // Reduce attack cooldown
        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;
        }


        // -----------------------------------------------------
        // ATTACKING
        // -----------------------------------------------------

        if (isAttacking)
        {
            HandleAttack();
            return;
        }


        // -----------------------------------------------------
        // DISTANCE TO PLAYER
        // -----------------------------------------------------

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );


        // -----------------------------------------------------
        // PLAYER OUTSIDE DETECTION RANGE
        // -----------------------------------------------------

        if (distance > detectionRange)
        {
            StopMoving();
            return;
        }


        // Always face the player
        FacePlayer();


        // -----------------------------------------------------
        // PLAYER IS IN ATTACK RANGE
        // -----------------------------------------------------

        if (distance <= attackRange)
        {
            StopMoving();

            if (attackCooldownTimer <= 0f)
            {
                StartAttack();
            }

            return;
        }


        // -----------------------------------------------------
        // MOVE TOWARD PLAYER
        // -----------------------------------------------------

        if (distance > stopDistance)
        {
            MoveTowardsPlayer();
        }
        else
        {
            StopMoving();
        }
    }


    // =========================================================
    // FIND PLAYER
    // =========================================================

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }


    // =========================================================
    // MOVEMENT
    // =========================================================

    private void MoveTowardsPlayer()
    {
        if (rb == null || player == null)
            return;

        Vector2 direction =
            (player.position - transform.position).normalized;


        rb.linearVelocity = new Vector2(
            direction.x * moveSpeed,
            rb.linearVelocity.y
        );


        if (animator != null)
        {
            animator.SetBool("IsMoving", true);
        }
    }


    // =========================================================
    // STOP
    // =========================================================

    private void StopMoving()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }


        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
        }
    }


    // =========================================================
    // FACE PLAYER
    // =========================================================

    private void FacePlayer()
    {
        if (player == null || spriteRenderer == null)
            return;


        float difference =
            player.position.x - transform.position.x;


        // Skeleton sprite's original orientation faces RIGHT
        if (difference > 0.05f)
        {
            spriteRenderer.flipX = false;
        }
        else if (difference < -0.05f)
        {
            spriteRenderer.flipX = true;
        }
    }


    // =========================================================
    // START ATTACK
    // =========================================================

    private void StartAttack()
    {
        if (isDead)
            return;


        isAttacking = true;

        attackTimer = 0f;

        hasDealtDamage = false;


        // Stop skeleton while attacking
        StopMoving();


        // Start cooldown immediately
        attackCooldownTimer = attackCooldown;
        impactResolved = false;


        // Play attack animation
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Attack");
        }


        // =====================================================
        // DAMAGE IS DEALT HERE
        // =====================================================
        //
        // NO ANIMATION EVENT
        // NO ATTACK POINT
        // NO DAMAGE DELAY
        //
        // The moment the skeleton begins its slash,
        // the player is checked and damaged.
        // =====================================================

        // (damage now lands on the slash frame - see HandleAttack)
    }


    // =========================================================
    // ATTACK HANDLER
    // =========================================================

    private void HandleAttack()
    {
        attackTimer += Time.deltaTime;

        // the hit lands when the sword slash is drawn, not before
        if (!impactResolved && attackTimer >= attackDuration * attackHitPoint)
        {
            impactResolved = true;
            DealDamageImmediately();
        }


        // Keep skeleton still during attack
        StopMoving();


        // Finish attack
        if (attackTimer >= attackDuration)
        {
            FinishAttack();
        }
    }


    // =========================================================
    // DAMAGE PLAYER
    // =========================================================

    private void DealDamageImmediately()
    {
        if (isDead)
            return;


        if (hasDealtDamage)
            return;


        if (player == null)
            return;


        // Check distance
        float distance = Vector2.Distance(
            transform.position,
            player.position
        );


        // Player moved out of range before damage was applied
        if (distance > attackRange)
        {
            Debug.Log(
                "SKELETON ATTACKED BUT PLAYER WAS OUTSIDE ATTACK RANGE."
            );

            return;
        }


        // -----------------------------------------------------
        // FIND PLAYER HEALTH
        // -----------------------------------------------------

        PlayerHealth playerHealth =
            player.GetComponent<PlayerHealth>();


        // If PlayerHealth is on a parent object
        if (playerHealth == null)
        {
            playerHealth =
                player.GetComponentInParent<PlayerHealth>();
        }


        // -----------------------------------------------------
        // DAMAGE
        // -----------------------------------------------------

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);

            hasDealtDamage = true;


            Debug.Log(
                "SKELETON HIT PLAYER FOR "
                + attackDamage
                + " DAMAGE!"
            );
        }
        else
        {
            Debug.LogWarning(
                "SKELETON FOUND PLAYER BUT PlayerHealth COMPONENT WAS NOT FOUND!"
            );
        }
    }


    // =========================================================
    // FINISH ATTACK
    // =========================================================

    private void FinishAttack()
    {
        isAttacking = false;

        attackTimer = 0f;

        hasDealtDamage = false;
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
            "SKELETON HIT! HP = "
            + currentHealth
            + "/"
            + maxHealth
        );


        // Flash red
        StartCoroutine(HitFlash());


        // Hurt animation
        if (animator != null)
        {
            animator.ResetTrigger("Hurt");
            // (hurt animation removed - enemies keep acting when they are hit)
        }


        // Die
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


        spriteRenderer.color = Color.red;


        yield return new WaitForSeconds(
            hitFlashDuration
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

        isAttacking = false;


        StopMoving();


        // Death animation
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Hurt");

            animator.SetTrigger("Die");
        }


        // Stop physics movement
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;

            rb.bodyType =
                RigidbodyType2D.Kinematic;
        }


        // Disable collider
        if (skeletonCollider != null)
        {
            skeletonCollider.enabled = false;
        }


        Debug.Log("SKELETON DIED!");


        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }


    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        // Detection range
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );


        // Attack range
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}