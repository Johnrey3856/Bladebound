using System.Collections;
using UnityEngine;

public class GoblinEnemy : MonoBehaviour
{
    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;


    // =========================================================
    // MOVEMENT
    // =========================================================

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float patrolDistance = 3f;


    // =========================================================
    // DETECTION
    // =========================================================

    [Header("Detection")]
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float losePlayerRange = 9f;


    // =========================================================
    // MELEE ATTACK
    // =========================================================

    [Header("Melee Attack")]
    [SerializeField] private float attackRange = 1.5f;

    [SerializeField] private float attackCooldown = 1.2f;

    [SerializeField] private int attackDamage = 10;

    [Tooltip("Time after attack animation starts before damage is dealt.")]
    [SerializeField] private float attackHitDelay = 0.45f;

    [Tooltip("Total duration of the attack.")]
    [SerializeField] private float attackDuration = 1.0f;


    // =========================================================
    // DEATH
    // =========================================================

    [Header("Death")]
    [SerializeField] private float deathDestroyDelay = 1.2f;


    // =========================================================
    // DEBUG
    // =========================================================

    [Header("Debug")]
    [SerializeField] private bool showDebugMessages = true;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private Vector2 startingPosition;

    private int patrolDirection = 1;

    private bool chasing;
    private bool attacking;
    private bool dead;
    private bool attackHasHit;

    private float attackCooldownTimer;

    private Coroutine attackCoroutine;
    private Coroutine deathCoroutine;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        startingPosition = transform.position;


        if (rb == null)
            rb = GetComponent<Rigidbody2D>();


        if (animator == null)
            animator = GetComponentInChildren<Animator>();


        if (spriteRenderer == null)
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();


        FindPlayer();


        if (rb == null)
        {
            Debug.LogError(
                "GoblinEnemy: Rigidbody2D is missing!",
                this
            );
        }


        if (animator == null)
        {
            Debug.LogError(
                "GoblinEnemy: Animator is missing!",
                this
            );
        }


        if (spriteRenderer == null)
        {
            Debug.LogError(
                "GoblinEnemy: SpriteRenderer is missing!",
                this
            );
        }
    }


    // =========================================================
    // FIND PLAYER
    // =========================================================

    private void FindPlayer()
    {
        GameObject foundPlayer =
            GameObject.FindGameObjectWithTag("Player");


        if (foundPlayer != null)
        {
            player = foundPlayer.transform;


            if (showDebugMessages)
            {
                Debug.Log(
                    "GoblinEnemy: Player found: " +
                    foundPlayer.name
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "GoblinEnemy: No Player tag found."
            );
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (dead)
            return;


        // =====================================================
        // FIND PLAYER AGAIN IF NEEDED
        // =====================================================

        if (player == null)
        {
            FindPlayer();


            if (player == null)
            {
                Patrol();
                UpdateAnimation();
                return;
            }
        }


        // =====================================================
        // ATTACK COOLDOWN
        // =====================================================

        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;


            if (attackCooldownTimer < 0f)
                attackCooldownTimer = 0f;
        }


        // =====================================================
        // ATTACKING
        // =====================================================

        if (attacking)
        {
            StopHorizontalMovement();

            UpdateAnimation();

            return;
        }


        // =====================================================
        // PLAYER DISTANCE
        // =====================================================

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        // =====================================================
        // DETECTION
        // =====================================================

        if (!chasing)
        {
            if (distance <= detectionRange)
            {
                chasing = true;


                if (showDebugMessages)
                {
                    Debug.Log(
                        "GOBLIN DETECTED PLAYER!"
                    );
                }
            }
            else
            {
                Patrol();

                UpdateAnimation();

                return;
            }
        }


        // =====================================================
        // LOSE PLAYER
        // =====================================================

        if (distance > losePlayerRange)
        {
            chasing = false;


            if (showDebugMessages)
            {
                Debug.Log(
                    "GOBLIN LOST PLAYER!"
                );
            }


            Patrol();

            UpdateAnimation();

            return;
        }


        // =====================================================
        // FACE PLAYER
        // =====================================================

        FacePlayer();


        // =====================================================
        // ATTACK
        // =====================================================

        if (
            distance <= attackRange &&
            attackCooldownTimer <= 0f
        )
        {
            StartAttack();

            return;
        }


        // =====================================================
        // CHASE
        // =====================================================

        ChasePlayer();

        UpdateAnimation();
    }


    // =========================================================
    // PATROL
    // =========================================================

    private void Patrol()
    {
        if (dead || attacking)
            return;


        float distanceFromStart =
            transform.position.x -
            startingPosition.x;


        if (
            Mathf.Abs(distanceFromStart) >=
            patrolDistance
        )
        {
            patrolDirection *= -1;
        }


        Move(patrolDirection);
    }


    // =========================================================
    // CHASE PLAYER
    // =========================================================

    private void ChasePlayer()
    {
        if (player == null)
            return;


        float difference =
            player.position.x -
            transform.position.x;


        if (Mathf.Abs(difference) < 0.05f)
        {
            StopHorizontalMovement();
            return;
        }


        int direction =
            difference > 0f
                ? 1
                : -1;


        Move(direction);
    }


    // =========================================================
    // MOVE
    // =========================================================

    private void Move(int direction)
    {
        if (rb == null)
            return;


        if (dead || attacking)
        {
            StopHorizontalMovement();
            return;
        }


        rb.linearVelocity =
            new Vector2(
                direction * moveSpeed,
                rb.linearVelocity.y
            );


        FaceDirection(direction);
    }


    // =========================================================
    // STOP MOVEMENT
    // =========================================================

    private void StopHorizontalMovement()
    {
        if (rb == null)
            return;


        rb.linearVelocity =
            new Vector2(
                0f,
                rb.linearVelocity.y
            );
    }


    // =========================================================
    // FACE DIRECTION
    // =========================================================

    private void FaceDirection(int direction)
    {
        if (direction == 0)
            return;


        if (spriteRenderer != null)
        {
            // Sprite faces RIGHT by default.

            spriteRenderer.flipX =
                direction < 0;
        }
    }


    // =========================================================
    // FACE PLAYER
    // =========================================================

    private void FacePlayer()
    {
        if (player == null)
            return;


        float difference =
            player.position.x -
            transform.position.x;


        if (difference > 0.05f)
        {
            FaceDirection(1);
        }
        else if (difference < -0.05f)
        {
            FaceDirection(-1);
        }
    }


    // =========================================================
    // START ATTACK
    // =========================================================

    private void StartAttack()
    {
        if (dead)
            return;


        if (attacking)
            return;


        if (attackCooldownTimer > 0f)
            return;


        FacePlayer();


        attacking = true;

        attackHasHit = false;


        StopHorizontalMovement();


        attackCooldownTimer =
            attackCooldown;


        if (animator != null)
        {
            animator.ResetTrigger("Attack");

            animator.SetTrigger("Attack");
        }


        if (showDebugMessages)
        {
            Debug.Log(
                "GOBLIN STARTED ATTACK!"
            );
        }


        if (attackCoroutine != null)
        {
            StopCoroutine(
                attackCoroutine
            );
        }


        attackCoroutine =
            StartCoroutine(
                AttackRoutine()
            );
    }


    // =========================================================
    // ATTACK ROUTINE
    // =========================================================

    private IEnumerator AttackRoutine()
    {
        yield return new WaitForSeconds(
            attackHitDelay
        );


        AttackHit();


        float remainingTime =
            attackDuration -
            attackHitDelay;


        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(
                remainingTime
            );
        }


        attacking = false;

        attackHasHit = false;

        attackCoroutine = null;


        if (showDebugMessages)
        {
            Debug.Log(
                "GOBLIN ATTACK FINISHED!"
            );
        }
    }


    // =========================================================
    // ATTACK HIT
    // =========================================================

    private void AttackHit()
    {
        if (dead)
            return;


        if (!attacking)
            return;


        if (attackHasHit)
            return;


        attackHasHit = true;


        if (player == null)
            return;


        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        if (distance > attackRange)
        {
            if (showDebugMessages)
            {
                Debug.Log(
                    "GOBLIN ATTACK MISSED!"
                );
            }

            return;
        }


        PlayerHealth playerHealth =
            player.GetComponent<PlayerHealth>();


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


            if (showDebugMessages)
            {
                Debug.Log(
                    "GOBLIN HIT PLAYER FOR " +
                    attackDamage +
                    " DAMAGE!"
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "GOBLIN FOUND PLAYER BUT PlayerHealth " +
                "COMPONENT WAS NOT FOUND!"
            );
        }
    }


    // =========================================================
    // HURT
    // =========================================================

    public void Hurt()
    {
        if (dead)
            return;


        // Cancel attack when hit
        if (attackCoroutine != null)
        {
            StopCoroutine(
                attackCoroutine
            );

            attackCoroutine = null;
        }


        attacking = false;

        attackHasHit = false;


        StopHorizontalMovement();


        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger("Hurt");
        }


        if (showDebugMessages)
        {
            Debug.Log(
                "GOBLIN HURT!"
            );
        }
    }


    // =========================================================
    // DEATH
    // =========================================================

    public void Die()
    {
        if (dead)
            return;


        dead = true;

        chasing = false;

        attacking = false;

        attackHasHit = false;


        if (attackCoroutine != null)
        {
            StopCoroutine(
                attackCoroutine
            );

            attackCoroutine = null;
        }


        StopHorizontalMovement();


        // =====================================================
        // DISABLE PHYSICS
        // =====================================================

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.simulated = false;
        }


        // =====================================================
        // DISABLE COLLIDER
        // =====================================================

        Collider2D collider =
            GetComponent<Collider2D>();


        if (collider != null)
        {
            collider.enabled = false;
        }


        // =====================================================
        // DEATH ANIMATION
        // =====================================================

        if (animator != null)
        {
            animator.ResetTrigger("Attack");

            animator.ResetTrigger("Hurt");

            animator.SetBool(
                "Dead",
                true
            );
        }


        if (showDebugMessages)
        {
            Debug.Log(
                "GOBLIN DIED!"
            );
        }


        // =====================================================
        // DESTROY
        // =====================================================

        if (deathCoroutine != null)
        {
            StopCoroutine(
                deathCoroutine
            );
        }


        deathCoroutine =
            StartCoroutine(
                DestroyAfterDeath()
            );
    }


    // =========================================================
    // DESTROY AFTER DEATH
    // =========================================================

    private IEnumerator DestroyAfterDeath()
    {
        yield return new WaitForSeconds(
            deathDestroyDelay
        );


        Destroy(gameObject);
    }


    // =========================================================
    // ANIMATION
    // =========================================================

    private void UpdateAnimation()
    {
        if (animator == null)
            return;


        if (rb == null)
            return;


        if (attacking)
            return;


        animator.SetFloat(
            "Speed",
            Mathf.Abs(
                rb.linearVelocity.x
            )
        );
    }


    // =========================================================
    // DEBUG GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        // Detection
        Gizmos.color =
            Color.yellow;


        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );


        // Lose player
        Gizmos.color =
            Color.blue;


        Gizmos.DrawWireSphere(
            transform.position,
            losePlayerRange
        );


        // Attack
        Gizmos.color =
            Color.red;


        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}