using System.Collections;
using UnityEngine;

public class SlimeEnemyAI : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Detection")]
    public float detectionRange = 5f;
    public float attackRange = 1.2f;

    [Header("Movement")]
    public float moveSpeed = 2f;

    [Header("Attack")]
    public int attackDamage = 10;
    public float attackCooldown = 1f;

    [Header("References")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    private float attackTimer;
    private bool isAttacking;
    private bool isDead;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (isDead)
            return;

        if (target == null)
        {
            FindPlayer();
            return;
        }

        attackTimer -= Time.deltaTime;

        float distance = Vector2.Distance(
            transform.position,
            target.position
        );

        // Player outside detection range
        if (distance > detectionRange)
        {
            StopMoving();
            return;
        }

        // Player close enough to attack
        if (distance <= attackRange)
        {
            StopMoving();

            if (attackTimer <= 0f && !isAttacking)
            {
                StartCoroutine(AttackRoutine());
            }

            return;
        }

        // Player detected but too far away
        FollowPlayer();
    }

    private void FindPlayer()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            target = playerObject.transform;

            Debug.Log("SLIME FOUND PLAYER!");
        }
    }

    private void FollowPlayer()
    {
        if (target == null)
            return;

        float direction =
            target.position.x - transform.position.x;

        if (direction > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (direction < 0)
        {
            spriteRenderer.flipX = true;
        }

        rb.linearVelocity = new Vector2(
            Mathf.Sign(direction) * moveSpeed,
            rb.linearVelocity.y
        );

        if (animator != null)
        {
            animator.SetBool("isMoving", true);
        }
    }

    private void StopMoving()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );

        if (animator != null)
        {
            animator.SetBool("isMoving", false);
        }
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        StopMoving();

        // SLIME ATTACK ANIMATION
        if (animator != null)
        {
            animator.ResetTrigger("attack");
            animator.SetTrigger("attack");
        }

        // Small delay before damage
        yield return new WaitForSeconds(0.25f);   // hit lands when the tongue is fully out (clip frame 0.25s)

        if (target != null)
        {
            float distance = Vector2.Distance(
                transform.position,
                target.position
            );

            if (distance <= attackRange + 0.2f)
            {
                PlayerHealth playerHealth =
                    target.GetComponent<PlayerHealth>();

                if (playerHealth != null)
                {
                    Debug.Log("SLIME ATTACKED PLAYER!");

                    playerHealth.TakeDamage(attackDamage);
                }
            }
        }

        yield return new WaitForSeconds(0.27f);   // rest of the 0.52s attack animation

        isAttacking = false;
    }

    public void StopAI()
    {
        isDead = true;

        StopMoving();

        StopAllCoroutines();
    }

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