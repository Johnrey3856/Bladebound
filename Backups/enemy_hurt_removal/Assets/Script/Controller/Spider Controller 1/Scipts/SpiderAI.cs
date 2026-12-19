using System.Collections;
using UnityEngine;

public class SpiderAI : MonoBehaviour
{
    // =========================================================
    // PLAYER
    // =========================================================

    [Header("Player")]
    [SerializeField] private Transform player;


    // =========================================================
    // REFERENCES
    // =========================================================

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;

    [SerializeField] private Animator animator;

    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private Collider2D spiderCollider;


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
    [SerializeField] private float detectionRange = 7f;

    [SerializeField] private float losePlayerRange = 10f;


    // =========================================================
    // WEB ATTACK
    // =========================================================

    [Header("Web Attack")]
    [SerializeField] private GameObject webPrefab;

    [SerializeField] private Transform webSpawnPoint;

    [SerializeField] private float webAttackRange = 5f;

    [SerializeField] private float webCooldown = 2.5f;

    [SerializeField] private int webDamage = 5;


    // =========================================================
    // POUNCE
    // =========================================================

    [Header("Pounce")]
    [SerializeField] private float pounceRange = 3f;

    [SerializeField] private float pounceVerticalRange = 2f;

    [SerializeField] private float pounceHorizontalForce = 5f;

    [SerializeField] private float pounceVerticalForce = 8f;

    [SerializeField] private float pounceDuration = 0.74f;

    [SerializeField] private float pounceCooldown = 2f;

    [SerializeField] private int pounceDamage = 10;


    // =========================================================
    // DEBUG
    // =========================================================

    [Header("Debug")]
    [SerializeField] private bool showDebugMessages = true;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private Vector2 startingPosition;

    private bool chasing;

    private bool attacking;

    private bool dead;

    private bool pounceActive;

    private bool pounceHasHit;

    private int patrolDirection = 1;

    private float webCooldownTimer;

    private float pounceCooldownTimer;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spiderCollider == null)
            spiderCollider = GetComponent<Collider2D>();
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        startingPosition = transform.position;

        FindPlayer();

        if (rb == null)
        {
            Debug.LogError(
                "SpiderAI: Rigidbody2D is missing!"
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
                    "SpiderAI: Player found: "
                    + foundPlayer.name
                );
            }
        }
        else
        {
            Debug.LogError(
                "SpiderAI: No GameObject with the 'Player' tag was found!"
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


        // -----------------------------------------------------
        // FIND PLAYER
        // -----------------------------------------------------

        if (player == null)
        {
            FindPlayer();

            if (player == null)
                return;
        }


        // -----------------------------------------------------
        // COOLDOWNS
        // -----------------------------------------------------

        if (webCooldownTimer > 0f)
            webCooldownTimer -= Time.deltaTime;

        if (pounceCooldownTimer > 0f)
            pounceCooldownTimer -= Time.deltaTime;


        // -----------------------------------------------------
        // POUNCE ACTIVE
        // -----------------------------------------------------

        if (pounceActive)
        {
            UpdateAnimation();

            return;
        }


        // -----------------------------------------------------
        // ATTACK ACTIVE
        // -----------------------------------------------------

        if (attacking)
        {
            StopHorizontalMovement();

            return;
        }


        // -----------------------------------------------------
        // DISTANCES
        // -----------------------------------------------------

        float horizontalDistance =
            Mathf.Abs(
                player.position.x -
                transform.position.x
            );

        float verticalDistance =
            Mathf.Abs(
                player.position.y -
                transform.position.y
            );

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );


        // -----------------------------------------------------
        // DETECTION
        // -----------------------------------------------------

        if (!chasing)
        {
            if (distance <= detectionRange)
            {
                chasing = true;

                if (showDebugMessages)
                {
                    Debug.Log(
                        "SPIDER DETECTED PLAYER!"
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


        // -----------------------------------------------------
        // LOSE PLAYER
        // -----------------------------------------------------

        if (distance > losePlayerRange)
        {
            chasing = false;

            if (showDebugMessages)
            {
                Debug.Log(
                    "SPIDER LOST PLAYER!"
                );
            }

            Patrol();

            UpdateAnimation();

            return;
        }


        // -----------------------------------------------------
        // FACE PLAYER
        // -----------------------------------------------------

        FacePlayer();


        // -----------------------------------------------------
        // POUNCE
        // -----------------------------------------------------

        if (
            pounceCooldownTimer <= 0f &&
            horizontalDistance <= pounceRange &&
            verticalDistance <= pounceVerticalRange
        )
        {
            if (showDebugMessages)
            {
                Debug.Log(
                    "SPIDER POUNCE RANGE DETECTED!"
                );
            }

            StartCoroutine(
                PounceRoutine()
            );

            return;
        }


        // -----------------------------------------------------
        // WEB ATTACK
        // -----------------------------------------------------

        if (
            webCooldownTimer <= 0f &&
            distance <= webAttackRange
        )
        {
            StartCoroutine(
                WebAttackRoutine()
            );

            return;
        }


        // -----------------------------------------------------
        // CHASE
        // -----------------------------------------------------

        ChasePlayer();

        UpdateAnimation();
    }


    // =========================================================
    // PATROL
    // =========================================================

    private void Patrol()
    {
        float distanceFromStart =
            transform.position.x -
            startingPosition.x;

        if (
            Mathf.Abs(distanceFromStart)
            >= patrolDistance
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

        rb.linearVelocity =
            new Vector2(
                direction * moveSpeed,
                rb.linearVelocity.y
            );

        FaceDirection(direction);
    }


    // =========================================================
    // STOP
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
        if (spriteRenderer == null)
            return;

        spriteRenderer.flipX =
            direction < 0;
    }


    // =========================================================
    // FACE PLAYER
    // =========================================================

    private void FacePlayer()
    {
        if (
            player == null ||
            spriteRenderer == null
        )
        {
            return;
        }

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
    // WEB ATTACK
    // =========================================================

    private IEnumerator WebAttackRoutine()
    {
        attacking = true;

        StopHorizontalMovement();

        webCooldownTimer =
            webCooldown;

        FacePlayer();

        if (animator != null)
        {
            animator.ResetTrigger("Attack");

            animator.SetTrigger("Attack");
        }

        yield return new WaitForSeconds(0.40f);   // web leaves the mouth at about 0.4s of the animation

        if (!dead)
        {
            FireWeb();
        }

        yield return new WaitForSeconds(0.62f);   // rest of the 1.02s animation

        attacking = false;
    }


    // =========================================================
    // FIRE WEB
    // =========================================================

    private void FireWeb()
    {
        if (webPrefab == null)
        {
            Debug.LogError(
                "SpiderAI: Web Prefab is not assigned!"
            );

            return;
        }

        if (webSpawnPoint == null)
        {
            Debug.LogError(
                "SpiderAI: Web Spawn Point is not assigned!"
            );

            return;
        }

        if (player == null)
            return;


        // The spider art faces right and the spider flips by mirroring its sprite,
        // so the spawn point (the snout) has to be mirrored when it faces left.
        Vector3 spawnOffset = webSpawnPoint.position - transform.position;

        if (spriteRenderer != null && spriteRenderer.flipX)
            spawnOffset.x = -spawnOffset.x;

        Vector3 spawnPosition = transform.position + spawnOffset;

        Vector2 direction =
            (
                player.position -
                spawnPosition
            ).normalized;


        GameObject webObject =
            Instantiate(
                webPrefab,
                spawnPosition,
                Quaternion.identity
            );


        SpiderWeb web =
            webObject.GetComponent<SpiderWeb>();


        if (web == null)
        {
            Debug.LogError(
                "SpiderAI: SpiderWeb.cs is missing from the Web Prefab!"
            );

            Destroy(webObject);

            return;
        }


        web.Initialize(
            direction,
            webDamage
        );
    }


    // =========================================================
    // POUNCE ROUTINE
    // =========================================================

    private IEnumerator PounceRoutine()
    {
        pounceActive = true;

        attacking = true;

        pounceHasHit = false;


        // Start cooldown immediately
        pounceCooldownTimer =
            pounceCooldown;


        StopHorizontalMovement();

        FacePlayer();


        // -----------------------------------------------------
        // DIRECTION
        // -----------------------------------------------------

        float difference =
            player.position.x -
            transform.position.x;


        float direction =
            difference >= 0f
                ? 1f
                : -1f;


        FaceDirection(
            direction > 0f
                ? 1
                : -1
        );


        // -----------------------------------------------------
        // PHYSICS
        // -----------------------------------------------------

        // Crouch first (animation 0 - 0.28s), then leap when the animation does
        if (animator != null)
        {
            animator.ResetTrigger("Pounce");
            animator.SetTrigger("Pounce");
        }

        pounceActive = false;   // harmless while crouching

        yield return new WaitForSeconds(0.28f);

        if (dead)
        {
            attacking = false;
            yield break;
        }

        pounceActive = true;

        if (rb != null)
        {
            rb.WakeUp();

            rb.linearVelocity =
                Vector2.zero;

            rb.linearVelocity =
                new Vector2(
                    direction *
                    pounceHorizontalForce,

                    pounceVerticalForce
                );
        }


        if (showDebugMessages)
        {
            Debug.Log(
                "SPIDER ACTUAL POUNCE!"
            );
        }


        // -----------------------------------------------------
        // ANIMATION
        // -----------------------------------------------------

        // (the pounce animation now starts before the leap, see above)


        // -----------------------------------------------------
        // WAIT
        // -----------------------------------------------------

        yield return new WaitForSeconds(
            pounceDuration
        );


        // -----------------------------------------------------
        // END
        // -----------------------------------------------------

        pounceActive = false;

        attacking = false;


        if (showDebugMessages)
        {
            Debug.Log(
                "SPIDER POUNCE FINISHED!"
            );
        }
    }


    // =========================================================
    // POUNCE DAMAGE
    // =========================================================

    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (!pounceActive)
            return;

        if (pounceHasHit)
            return;

        if (
            !collision.gameObject.CompareTag(
                "Player"
            )
        )
        {
            return;
        }


        pounceHasHit = true;


        // -----------------------------------------------------
        // PLAYER HEALTH
        // -----------------------------------------------------

        PlayerHealth playerHealth =
            collision.gameObject
            .GetComponent<PlayerHealth>();


        if (playerHealth == null)
        {
            playerHealth =
                collision.gameObject
                .GetComponentInParent<PlayerHealth>();
        }


        // -----------------------------------------------------
        // DAMAGE
        // -----------------------------------------------------

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(
                pounceDamage
            );


            if (showDebugMessages)
            {
                Debug.Log(
                    "SPIDER POUNCE HIT PLAYER FOR "
                    + pounceDamage
                    + " DAMAGE!"
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "SPIDER FOUND PLAYER BUT PlayerHealth COMPONENT WAS NOT FOUND!"
            );
        }
    }


    // =========================================================
    // HURT
    // =========================================================
    // SpiderHealth calls this.
    // =========================================================

    public void Hurt()
    {
        if (dead)
            return;


        if (animator != null)
        {
            animator.ResetTrigger("Hurt");

            animator.SetTrigger("Hurt");
        }
    }


    // =========================================================
    // DEATH
    // =========================================================
    // SpiderHealth calls this when HP reaches 0.
    // =========================================================

    public void Die()
    {
        if (dead)
            return;


        dead = true;

        attacking = false;

        pounceActive = false;


        StopHorizontalMovement();


        // -----------------------------------------------------
        // DEATH ANIMATION
        // -----------------------------------------------------

        if (animator != null)
        {
            animator.ResetTrigger("Attack");

            animator.ResetTrigger("Pounce");

            animator.ResetTrigger("Hurt");

            animator.SetBool(
                "Dead",
                true
            );
        }


        // -----------------------------------------------------
        // STOP PHYSICS
        // -----------------------------------------------------

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.simulated = false;
        }


        // -----------------------------------------------------
        // DISABLE COLLIDER
        // -----------------------------------------------------

        if (spiderCollider != null)
        {
            spiderCollider.enabled = false;
        }


        if (showDebugMessages)
        {
            Debug.Log(
                "SPIDER DIED!"
            );
        }


        // -----------------------------------------------------
        // DESTROY
        // -----------------------------------------------------

        Destroy(
            gameObject,
            1.2f
        );
    }


    // =========================================================
    // ANIMATION
    // =========================================================

    private void UpdateAnimation()
    {
        if (
            animator == null ||
            rb == null
        )
        {
            return;
        }


        if (pounceActive)
            return;


        animator.SetFloat(
            "Speed",
            Mathf.Abs(
                rb.linearVelocity.x
            )
        );
    }


    // =========================================================
    // GIZMOS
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


        // Web
        Gizmos.color =
            Color.blue;

        Gizmos.DrawWireSphere(
            transform.position,
            webAttackRange
        );


        // Pounce
        Gizmos.color =
            Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            pounceRange
        );
    }
}