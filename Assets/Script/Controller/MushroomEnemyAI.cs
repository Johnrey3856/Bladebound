using System.Collections;
using UnityEngine;

// =============================================================
// MUSHROOM ENEMIES  (Level 10)
//
// One script, three monsters (pick the KIND on the prefab):
//
//   SPORELING       a small, quick mushroom imp. It scurries toward
//                   you and, when close, bursts a cloud of poison spores
//                   around itself (hurts everything near it).
//
//   MAWCAP          an ambush plant. It never moves: it sits still,
//                   wakes up when you come near (ALERT) and SNAPS ITS
//                   JAWS shut on anything in front of it, then needs a
//                   moment to recover. Stay out of its reach, or hit it
//                   right after its bite.
//
//   TOADSTOOL BRUTE a heavy moss golem. It lumbers toward you, rears up
//                   and smashes the ground (MUSHROOM SLAM): the ground
//                   shakes around it. JUMP to avoid it!
//
// Like the other enemies, being hit does NOT stop an attack (it only
// flashes). When one dies it collapses and its body stays on the platform.
//
// The timings below match the animation clips (see MushroomMonsterBuilder).
// =============================================================

public enum MushroomKind
{
    Sporeling,
    Mawcap,
    ToadstoolBrute
}

public class MushroomEnemyAI : MonoBehaviour
{
    public MushroomKind kind = MushroomKind.Sporeling;

    [Header("Health")]
    public float maxHealth = 40f;

    [Header("Attack")]
    public float damage = 10f;
    public float attackRange = 2.2f;      // how close it must be to start an attack
    public float attackRadius = 2.6f;     // how far the attack reaches
    public float attackCooldown = 1.6f;

    [Header("Moving")]
    public float detectionRange = 12f;
    public float walkSpeed = 3.5f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    // when the hit lands, and how long the whole attack takes (seconds, matching the clips)
    private float hitTime = 0.45f;
    private float attackLength = 0.82f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private float lastHitFlash;
    private int facing = 1;
    private bool walking;
    private bool alerted;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;

    // =========================================================
    // SETUP
    // =========================================================

    // how hard it is to push around (see EnemyBodyBoundary)
    public static float BodyResistance(GameObject enemy)
    {
        MushroomEnemyAI ai = enemy.GetComponent<MushroomEnemyAI>();

        if (ai == null)
            return 0.5f;

        switch (ai.kind)
        {
            case MushroomKind.Mawcap: return 0.05f;
            case MushroomKind.ToadstoolBrute: return 0.22f;
            default: return 0.5f;
        }
    }

    private void Awake()
    {
        currentHealth = maxHealth;

        body = GetComponent<Rigidbody2D>();
        solids = GetComponentsInChildren<Collider2D>();

        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;

        switch (kind)
        {
            case MushroomKind.Sporeling:
                hitTime = 0.45f; attackLength = 0.82f;      // 9 frames at 11 fps
                break;
            case MushroomKind.Mawcap:
                hitTime = 0.29f; attackLength = 0.64f;      // 9 frames at 14 fps, the jaws shut on frame 4
                break;
            case MushroomKind.ToadstoolBrute:
                hitTime = 0.75f; attackLength = 1.5f;       // wind-up 0.5 s, slam 0.5 s (impact 0.25 s in), recovery 0.5 s
                break;
        }

        cooldown = Random.Range(0.5f, 1.2f);
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");

        if (found != null)
            player = found.transform;
    }

    // =========================================================
    // EVERY FRAME
    // =========================================================

    private void Update()
    {
        if (dead)
            return;

        if (player == null)
            FindPlayer();

        cooldown -= Time.deltaTime;

        if (animator != null)
        {
            animator.SetBool("Walk", walking && !busy);
            animator.SetBool("Alert", alerted);
        }

        // face the player (the pictures face right)
        if (spriteRenderer != null && player != null && !busy)
        {
            float dx = player.position.x - transform.position.x;

            if (Mathf.Abs(dx) > 0.3f)
                facing = dx > 0f ? 1 : -1;
        }

        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0;
    }

    private void FixedUpdate()
    {
        if (dead || body == null)
            return;

        if (busy)
            return;

        if (player == null)
        {
            Stop();
            return;
        }

        Vector2 toPlayer = player.position - transform.position;
        float distance = Mathf.Abs(toPlayer.x);
        float height = player.position.y - transform.position.y;
        bool near = distance <= detectionRange && Mathf.Abs(height) <= 5f;

        // the Mawcap just waits, wakes up and bites
        if (kind == MushroomKind.Mawcap)
        {
            alerted = distance <= detectionRange * 0.8f && Mathf.Abs(height) <= 4f;
            Stop();

            if (alerted && cooldown <= 0f && distance <= attackRange && Mathf.Abs(height) < 2.6f)
                StartCoroutine(Attack());

            return;
        }

        if (!near)
        {
            Stop();
            return;
        }

        if (cooldown <= 0f && distance <= attackRange && Mathf.Abs(height) < 2.6f)
        {
            StartCoroutine(Attack());
            return;
        }

        // walk toward the player until close (never off the edge of a platform)
        if (distance > attackRange * 0.8f && GroundAhead(Mathf.Sign(toPlayer.x)))
        {
            body.linearVelocity = new Vector2(Mathf.Sign(toPlayer.x) * walkSpeed, body.linearVelocity.y);
            walking = true;
        }
        else
        {
            Stop();
        }
    }

    private void Stop()
    {
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        walking = false;
    }

    // is there floor in front of its feet?
    private bool GroundAhead(float direction)
    {
        Collider2D mine = null;

        foreach (Collider2D c in solids)
        {
            if (c != null && !c.isTrigger && c.enabled)
            {
                mine = c;
                break;
            }
        }

        if (mine == null)
            return true;

        Bounds b = mine.bounds;
        Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + 0.35f), b.min.y + 0.3f);

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 1.6f))
        {
            Collider2D c = hit.collider;

            if (c == null || c.isTrigger || c.transform.IsChildOf(transform))
                continue;

            if (c.CompareTag("Player") || c.CompareTag("Enemy") || c.GetComponentInParent<PlayerController>() != null)
                continue;

            if (c.GetComponentInParent<EnemyCorpse>() != null || c.gameObject.layer == LayerMask.NameToLayer("Enemy"))
                continue;

            return true;
        }

        return false;
    }

    // =========================================================
    // THE ATTACK
    // =========================================================

    private IEnumerator Attack()
    {
        busy = true;
        walking = false;
        Stop();

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Attack");

        yield return new WaitForSeconds(hitTime);

        if (!dead && player != null)
        {
            float dx = (player.position.x - transform.position.x) * facing;
            float feet = player.position.y - transform.position.y;

            bool hit;

            if (kind == MushroomKind.Sporeling)
            {
                // a cloud all around it
                hit = Mathf.Abs(player.position.x - transform.position.x) <= attackRadius && Mathf.Abs(feet) < 2.4f;
            }
            else if (kind == MushroomKind.Mawcap)
            {
                // the jaws close on whatever is in front of it
                hit = dx > -0.8f && dx <= attackRadius && Mathf.Abs(feet) < 2.6f;
            }
            else
            {
                // the ground shakes: only things standing on it are hurt (jump to avoid it)
                Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
                bool onGround = feet < 1.9f && (prb == null || Mathf.Abs(prb.linearVelocity.y) < 4f);
                hit = Mathf.Abs(player.position.x - transform.position.x) <= attackRadius && onGround;
            }

            if (hit)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(damage);
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0.05f, attackLength - hitTime) + 0.1f);

        // the Mawcap needs a moment to pull its jaws back
        if (kind == MushroomKind.Mawcap)
            yield return new WaitForSeconds(0.6f);

        busy = false;
        cooldown = attackCooldown;
    }

    // =========================================================
    // HEALTH
    // =========================================================

    // Being hit never interrupts an attack (like the other enemies); it only flashes.
    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f)
            return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);

        // a little stagger, but only while it is not in the middle of an attack
        if (!busy && animator != null && Time.time - lastHitFlash > 0.35f)
        {
            animator.SetTrigger("Hit");
            lastHitFlash = Time.time;
        }

        StartCoroutine(FlashRed());

        if (currentHealth <= 0f)
            Die();
    }

    private IEnumerator FlashRed()
    {
        if (spriteRenderer == null)
            yield break;

        spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);

        yield return new WaitForSeconds(0.08f);

        if (!dead)
            spriteRenderer.color = baseColor;
    }

    private void Die()
    {
        if (dead)
            return;

        dead = true;

        StopAllCoroutines();

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }

        foreach (Collider2D c in solids)
        {
            if (c != null)
                c.enabled = false;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = baseColor;

        if (animator != null)
            animator.SetTrigger("Die");

        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }

    public bool IsDead()
    {
        return dead;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRadius);
    }
}
