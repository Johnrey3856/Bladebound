using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SlimeAI : MonoBehaviour
{
    private enum State
    {
        Patrol,
        Chase,
        Attack
    }

    [Header("Detection & Target")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float detectionRange = 5f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float patrolDistance = 3f;

    [Header("Attack Settings")]
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDamage = 10f;

    private State currentState = State.Patrol;
    private Rigidbody2D rb;
    private PlayerHealth playerHealth;
    private float attackTimer;

    private Vector2 startingPosition;
    private int patrolDirection = 1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        startingPosition = transform.position;

        if (playerTransform == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                playerTransform = playerObject.transform;
                playerTransform.TryGetComponent(out playerHealth);
            }
            else
            {
                Debug.LogWarning($"[{gameObject.name}] No object with 'Player' tag found in scene.");
            }
        }
        else
        {
            playerTransform.TryGetComponent(out playerHealth);
        }
    }

    private void Update()
    {
        UpdateAttackTimer();
        EvaluateState();
    }

    private void FixedUpdate()
    {
        ExecuteStateBehavior();
    }

    // =========================
    // STATE EVALUATION & TIMERS
    // =========================

    private void UpdateAttackTimer()
    {
        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }
    }

    private void EvaluateState()
    {
        if (playerTransform == null)
        {
            currentState = State.Patrol;
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer <= attackRange)
        {
            currentState = State.Attack;
        }
        else if (distanceToPlayer <= detectionRange)
        {
            currentState = State.Chase;
        }
        else
        {
            currentState = State.Patrol;
        }
    }

    private void ExecuteStateBehavior()
    {
        switch (currentState)
        {
            case State.Patrol:
                Patrol();
                break;

            case State.Chase:
                Chase();
                break;

            case State.Attack:
                Attack();
                break;
        }
    }

    // =========================
    // BEHAVIORS
    // =========================

    private void Patrol()
    {
        float leftLimit = startingPosition.x - patrolDistance;
        float rightLimit = startingPosition.x + patrolDistance;

        rb.linearVelocity = new Vector2(patrolDirection * moveSpeed, rb.linearVelocity.y);

        if (transform.position.x >= rightLimit && patrolDirection > 0)
        {
            patrolDirection = -1;
            SetFacingDirection(patrolDirection);
        }
        else if (transform.position.x <= leftLimit && patrolDirection < 0)
        {
            patrolDirection = 1;
            SetFacingDirection(patrolDirection);
        }
    }

    private void Chase()
    {
        if (playerTransform == null) return;

        float directionX = Mathf.Sign(playerTransform.position.x - transform.position.x);

        rb.linearVelocity = new Vector2(directionX * moveSpeed, rb.linearVelocity.y);
        SetFacingDirection(directionX);
    }

    private void Attack()
    {
        StopHorizontalMovement();

        if (attackTimer <= 0f)
        {
            PerformAttack();
            attackTimer = attackCooldown;
        }
    }

    private void PerformAttack()
    {
        Debug.Log($"🔥 {gameObject.name} attacks!");

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
        }
        else if (playerTransform != null && playerTransform.TryGetComponent(out playerHealth))
        {
            playerHealth.TakeDamage(attackDamage);
        }
        else
        {
            Debug.LogWarning($"[{gameObject.name}] Target does not have a PlayerHealth component attached!");
        }
    }

    private void StopHorizontalMovement()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void SetFacingDirection(float directionX)
    {
        if (Mathf.Approximately(directionX, 0f)) return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(directionX);
        transform.localScale = scale;
    }

    // =========================
    // DEBUG GIZMOS
    // =========================

    private void OnDrawGizmosSelected()
    {
        // Detection Range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Attack Range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Patrol Zone
        Vector3 origin = Application.isPlaying ? (Vector3)startingPosition : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);
    }
}