using System.Collections;
using UnityEngine;

public class GhostAI : MonoBehaviour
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
    [SerializeField] private int maxHealth = 50;

    public int CurrentHealth => currentHealth;

    private int currentHealth;
    private bool isDead;


    // =========================================================
    // DETECTION
    // =========================================================

    [Header("Detection")]
    [SerializeField] private float detectionRange = 12f;


    // =========================================================
    // NORMAL FLYING MOVEMENT
    // =========================================================

    [Header("Flying Movement")]

    // Speed while normally following the player.
    [SerializeField] private float moveSpeed = 2f;

    // Ghost stops trying to move when it gets this close.
    [SerializeField] private float stopDistance = 3.5f;

    // Ghost doesn't constantly try to match the player's Y.
    // This prevents unnecessary vertical shaking.
    [SerializeField] private float verticalFollowTolerance = 0.5f;


    // =========================================================
    // DASH
    // =========================================================

    [Header("Dash")]

    // Ghost can dash when player is within this distance.
    [SerializeField] private float dashRange = 7f;

    // How far the Ghost travels during the dash.
    [SerializeField] private float dashDistance = 5f;

    // Dash movement speed.
    [SerializeField] private float dashSpeed = 14f;

    // Dash cooldown minimum.
    [SerializeField] private float minDashCooldown = 5f;

    // Dash cooldown maximum.
    [SerializeField] private float maxDashCooldown = 7f;


    // =========================================================
    // RETREAT
    // =========================================================

    [Header("Retreat")]

    // Speed while retreating.
    [SerializeField] private float retreatSpeed = 1.5f;

    // Ghost stops retreating after reaching this distance.
    [SerializeField] private float retreatStopDistance = 6f;


    // =========================================================
    // ATTACK
    // =========================================================

    [Header("Attack")]

    // Distance required to attack.
    [SerializeField] private float attackRange = 2.5f;

    // Damage dealt to player.
    [SerializeField] private int attackDamage = 15;

    // How long Ghost remains in attack state.
    [SerializeField] private float attackDuration = 0.63f;

    [Tooltip("When during the attack (0-1) the lunge actually hits.")]
    [SerializeField, Range(0.1f, 0.9f)] private float attackHitPoint = 0.52f;

    private bool impactResolved;

    // Time before Ghost can attack again.
    [SerializeField] private float attackCooldown = 1f;


    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("References")]

    [SerializeField] private Animator animator;

    [SerializeField] private Rigidbody2D rb;

    [SerializeField] private Collider2D ghostCollider;

    [SerializeField] private SpriteRenderer spriteRenderer;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private bool isDashing;

    private bool isAttacking;

    private bool isRetreating;

    private float attackTimer;

    private float attackCooldownTimer;

    private float nextDashTime;


    // =========================================================
    // ANIMATOR HASHES
    // =========================================================

    private static readonly int AttackTrigger =
        Animator.StringToHash("Attack");

    private static readonly int DashTrigger =
        Animator.StringToHash("Dash");

    private static readonly int IsMoving =
        Animator.StringToHash("IsMoving");

    private static readonly int HurtTrigger =
        Animator.StringToHash("Hurt");

    private static readonly int DieTrigger =
        Animator.StringToHash("Die");


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        currentHealth = maxHealth;


        if (animator == null)
            animator = GetComponent<Animator>();


        if (rb == null)
            rb = GetComponent<Rigidbody2D>();


        if (ghostCollider == null)
            ghostCollider = GetComponent<Collider2D>();


        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        FindPlayer();


        // Prevent immediate dash when the Ghost spawns.
        nextDashTime = Time.time + 2f;


        // Ghost is a flying enemy.
        if (rb != null)
        {
            rb.gravityScale = 0f;
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead)
            return;


        // Find player if reference is missing.
        if (player == null)
        {
            FindPlayer();
            return;
        }


        // =====================================================
        // ATTACK COOLDOWN
        // =====================================================

        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;
        }


        // =====================================================
        // ATTACKING
        // =====================================================

        if (isAttacking)
        {
            HandleAttack();
            return;
        }


        // =====================================================
        // DASHING
        // =====================================================

        if (isDashing)
        {
            return;
        }


        // =====================================================
        // DISTANCE TO PLAYER
        // =====================================================

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        // =====================================================
        // PLAYER OUTSIDE DETECTION
        // =====================================================

        if (distance > detectionRange)
        {
            StopMoving();
            return;
        }


        // =====================================================
        // FACE PLAYER
        // =====================================================

        FacePlayer();


        // =====================================================
        // ATTACK RANGE
        // =====================================================

        if (distance <= attackRange)
        {
            StopMoving();


            // Attack if cooldown is finished.
            if (attackCooldownTimer <= 0f)
            {
                StartAttack();
            }
            else
            {
                // Attack is cooling down.
                // Retreat instead of standing still.
                HandleRetreat(distance);
            }


            return;
        }


        // =====================================================
        // DASH
        // =====================================================

        if (distance <= dashRange &&
            Time.time >= nextDashTime)
        {
            StopMoving();

            StartCoroutine(
                DashRoutine()
            );

            return;
        }


        // =====================================================
        // DASH COOLDOWN
        // =====================================================

        if (Time.time < nextDashTime)
        {
            // If player is still reasonably close,
            // retreat while waiting for dash.
            if (distance < retreatStopDistance)
            {
                HandleRetreat(distance);
            }
            else
            {
                StopMoving();
            }

            return;
        }


        // =====================================================
        // NORMAL FOLLOW
        // =====================================================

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
            player =
                playerObject.transform;
        }
    }


    // =========================================================
    // FLY TOWARDS PLAYER
    // =========================================================

    private void MoveTowardsPlayer()
    {
        if (player == null)
            return;


        Vector2 currentPosition =
            transform.position;


        Vector2 targetPosition =
            player.position;


        // =====================================================
        // VERTICAL TOLERANCE
        // =====================================================
        //
        // If Ghost and player are already close vertically,
        // don't constantly move up/down.
        // =====================================================

        float verticalDifference =
            targetPosition.y -
            currentPosition.y;


        if (Mathf.Abs(verticalDifference)
            <= verticalFollowTolerance)
        {
            targetPosition.y =
                currentPosition.y;
        }


        // =====================================================
        // MOVE
        // =====================================================

        Vector2 newPosition =
            Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );


        transform.position =
            newPosition;


        // =====================================================
        // ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.SetBool(
                IsMoving,
                true
            );
        }


        // Face movement/player direction.
        Vector2 movement =
            targetPosition -
            currentPosition;


        FaceMovementDirection(
            movement
        );
    }


    // =========================================================
    // RETREAT
    // =========================================================

    private void HandleRetreat(
        float distance
    )
    {
        if (distance >= retreatStopDistance)
        {
            StopRetreating();
            return;
        }


        RetreatFromPlayer();
    }


    private void RetreatFromPlayer()
    {
        if (player == null)
            return;


        isRetreating = true;


        Vector2 currentPosition =
            transform.position;


        // Direction AWAY from player.
        Vector2 direction =
            currentPosition -
            (Vector2)player.position;


        if (direction.sqrMagnitude
            < 0.001f)
        {
            direction =
                Vector2.right;
        }


        direction.Normalize();


        // Move away in BOTH X and Y.
        Vector2 newPosition =
            currentPosition +
            direction *
            retreatSpeed *
            Time.deltaTime;


        transform.position =
            newPosition;


        if (animator != null)
        {
            animator.SetBool(
                IsMoving,
                true
            );
        }


        FaceMovementDirection(
            direction
        );
    }


    // =========================================================
    // STOP RETREATING
    // =========================================================

    private void StopRetreating()
    {
        if (!isRetreating)
            return;


        isRetreating = false;

        StopMoving();
    }


    // =========================================================
    // STOP MOVING
    // =========================================================

    private void StopMoving()
    {
        if (rb != null)
        {
            // IMPORTANT:
            // Stop BOTH X and Y velocity.
            // This prevents the Ghost from drifting upward.
            rb.linearVelocity =
                Vector2.zero;
        }


        if (animator != null)
        {
            animator.SetBool(
                IsMoving,
                false
            );
        }
    }


    // =========================================================
    // FACE PLAYER
    // =========================================================

    private void FacePlayer()
    {
        if (player == null)
            return;


        Vector2 direction =
            player.position -
            transform.position;


        FaceMovementDirection(
            direction
        );
    }


    // =========================================================
    // FACE MOVEMENT
    // =========================================================

    private void FaceMovementDirection(
        Vector2 direction
    )
    {
        if (spriteRenderer == null)
            return;


        if (direction.x > 0.05f)
        {
            // Sprite faces right by default.
            spriteRenderer.flipX = false;
        }
        else if (direction.x < -0.05f)
        {
            spriteRenderer.flipX = true;
        }
    }


    // =========================================================
    // DASH
    // =========================================================

    private IEnumerator DashRoutine()
    {
        if (player == null)
            yield break;


        isDashing = true;

        isRetreating = false;


        // =====================================================
        // STOP NORMAL MOVEMENT
        // =====================================================

        StopMoving();


        // Face player before dash.
        FacePlayer();


        // =====================================================
        // DASH ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger(
                DashTrigger
            );

            animator.SetTrigger(
                DashTrigger
            );
        }


        // =====================================================
        // DASH DIRECTION
        // =====================================================

        Vector2 startPosition =
            transform.position;


        Vector2 direction =
            (
                (Vector2)player.position -
                startPosition
            ).normalized;


        if (direction == Vector2.zero)
        {
            direction =
                Vector2.right;
        }


        Vector2 targetPosition =
            startPosition +
            direction *
            dashDistance;


        // =====================================================
        // SAVE GRAVITY
        // =====================================================

        float oldGravity =
            0f;


        if (rb != null)
        {
            oldGravity =
                rb.gravityScale;


            // Ghost ignores gravity during dash.
            rb.gravityScale = 0f;


            rb.linearVelocity =
                Vector2.zero;
        }


        // =====================================================
        // PHASE THROUGH
        // =====================================================

        if (ghostCollider != null)
        {
            ghostCollider.enabled =
                false;
        }


        // =====================================================
        // DASH MOVEMENT
        // =====================================================

        while (
            Vector2.Distance(
                transform.position,
                targetPosition
            ) > 0.05f
        )
        {
            Vector2 newPosition =
                Vector2.MoveTowards(
                    transform.position,
                    targetPosition,
                    dashSpeed *
                    Time.deltaTime
                );


            transform.position =
                newPosition;


            yield return null;
        }


        // =====================================================
        // FINAL POSITION
        // =====================================================

        transform.position =
            targetPosition;


        // =====================================================
        // RESTORE COLLIDER
        // =====================================================

        if (ghostCollider != null)
        {
            ghostCollider.enabled =
                true;
        }


        // =====================================================
        // RESTORE GRAVITY
        // =====================================================

        if (rb != null)
        {
            rb.gravityScale =
                oldGravity;


            rb.linearVelocity =
                Vector2.zero;
        }


        isDashing = false;


        // =====================================================
        // DASH COOLDOWN
        // =====================================================

        float cooldown =
            Random.Range(
                minDashCooldown,
                maxDashCooldown
            );


        nextDashTime =
            Time.time +
            cooldown;


        Debug.Log(
            "GHOST DASH COOLDOWN: " +
            cooldown +
            " seconds"
        );


        // =====================================================
        // CHECK DISTANCE AFTER DASH
        // =====================================================

        if (player == null)
            yield break;


        float distanceAfterDash =
            Vector2.Distance(
                transform.position,
                player.position
            );


        Debug.Log(
            "GHOST DASH COMPLETE | " +
            "DISTANCE: " +
            distanceAfterDash
        );


        // =====================================================
        // ATTACK AFTER DASH
        // =====================================================

        if (distanceAfterDash <= attackRange)
        {
            StartAttack();
        }
        else
        {
            // Player isn't close enough to attack.
            // If still close, retreat.
            if (distanceAfterDash <
                retreatStopDistance)
            {
                HandleRetreat(
                    distanceAfterDash
                );
            }
        }
    }


    // =========================================================
    // START ATTACK
    // =========================================================

    private void StartAttack()
    {
        if (isAttacking ||
            isDead)
            return;


        if (player == null)
            return;


        // Make sure player is actually in range.
        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        if (distance > attackRange)
            return;


        isAttacking = true;

        attackTimer = 0f;


        // Stop movement.
        StopMoving();


        // Face player.
        FacePlayer();


        // =====================================================
        // ATTACK COOLDOWN
        // =====================================================

        attackCooldownTimer =
            attackCooldown;

        impactResolved = false;


        // =====================================================
        // ATTACK ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger(
                AttackTrigger
            );

            animator.SetTrigger(
                AttackTrigger
            );
        }


        Debug.Log(
            "GHOST ATTACK!"
        );


        // =====================================================
        // DAMAGE
        // =====================================================
        //
        // No Animation Event.
        // No Attack Point.
        // No damage delay.
        //
        // Damage happens when the attack begins.
        // =====================================================

        // (damage now lands on the lunge frame - see HandleAttack)
    }


    // =========================================================
    // ATTACK HANDLER
    // =========================================================

    private void HandleAttack()
    {
        attackTimer +=
            Time.deltaTime;

        // the hit lands on the lunge, not before it is drawn
        if (!impactResolved && attackTimer >= attackDuration * attackHitPoint)
        {
            impactResolved = true;
            DealDamage();
        }


        StopMoving();


        if (attackTimer >=
            attackDuration)
        {
            FinishAttack();
        }
    }


    // =========================================================
    // DAMAGE PLAYER
    // =========================================================

    private void DealDamage()
    {
        if (isDead)
            return;


        if (!isAttacking)
            return;


        if (player == null)
            return;


        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        if (distance > attackRange)
        {
            Debug.Log(
                "GHOST ATTACK MISSED!"
            );

            return;
        }


        // Find PlayerHealth on player.
        PlayerHealth playerHealth =
            player.GetComponent<PlayerHealth>();


        // Also check parent.
        if (playerHealth == null)
        {
            playerHealth =
                player.GetComponentInParent<PlayerHealth>();
        }


        if (playerHealth != null)
        {
            playerHealth.TakeDamage(
                attackDamage
            );


            Debug.Log(
                "GHOST HIT PLAYER FOR " +
                attackDamage +
                " DAMAGE!"
            );
        }
        else
        {
            Debug.LogWarning(
                "GHOST FOUND PLAYER BUT " +
                "PlayerHealth WAS NOT FOUND!"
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
    }


    // =========================================================
    // TAKE DAMAGE
    // =========================================================

    public void TakeDamage(
        int damage
    )
    {
        if (isDead)
            return;


        if (damage <= 0)
            return;


        currentHealth -=
            damage;


        currentHealth =
            Mathf.Clamp(
                currentHealth,
                0,
                maxHealth
            );


        Debug.Log(
            "GHOST HIT! HP = " +
            currentHealth +
            "/" +
            maxHealth
        );


        // Hurt animation.
        if (animator != null)
        {
            animator.ResetTrigger(
                HurtTrigger
            );

            // (hurt animation removed - enemies keep acting when they are hit)
        }


        // Death.
        if (currentHealth <= 0)
        {
            Die();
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


        // Stop all coroutines.
        StopAllCoroutines();


        isDashing = false;

        isAttacking = false;

        isRetreating = false;


        StopMoving();


        // =====================================================
        // DEATH ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger(
                AttackTrigger
            );

            animator.ResetTrigger(
                DashTrigger
            );

            animator.ResetTrigger(
                HurtTrigger
            );

            animator.SetTrigger(
                DieTrigger
            );
        }


        // =====================================================
        // STOP PHYSICS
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


        Debug.Log(
            "GHOST DIED!"
        );


        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }


    // =========================================================
    // STOP AI
    // =========================================================

    public void StopAI()
    {
        isDead = true;

        StopAllCoroutines();


        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;
        }
    }


    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        // Yellow = detection
        Gizmos.color =
            Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );


        // Cyan = dash
        Gizmos.color =
            Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            dashRange
        );


        // Red = attack
        Gizmos.color =
            Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );


        // Blue = retreat stopping distance
        Gizmos.color =
            Color.blue;

        Gizmos.DrawWireSphere(
            transform.position,
            retreatStopDistance
        );
    }
}