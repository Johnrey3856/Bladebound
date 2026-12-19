using System.Collections;
using UnityEngine;

// =============================================================
// SCARAB BRUTE
//
// A huge armoured beetle that stomps across the ruins.
//
//   WALKS         lumbers toward you
//   MANDIBLE BITE when you are close, it snaps its mandibles shut
//   CHARGE        crouches, then rushes at you in a cloud of dust
//   GROUND SLAM   rears up and smashes down: everything on the ground
//                 around it is hurt (JUMP to avoid it!)
//
// Like the other enemies, being hit does NOT stop it from fighting.
// When it dies it collapses and lies still.
//
// The timings below match the animation clips (see ScarabBruteBuilder):
//   bite    6 frames at 12 fps -> the mandibles close at 0.25 s
//   charge  8 frames at 10 fps -> the rush starts at 0.30 s
//   slam    8 frames at 10 fps -> it smashes down at 0.50 s
//   death   8 frames at 10 fps -> 0.8 s
// =============================================================

public class ScarabBruteAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 90f;

    [Header("Damage")]
    public float mandibleDamage = 14f;
    public float chargeDamage = 18f;
    public float slamDamage = 16f;

    [Header("Moving")]
    public float detectionRange = 13f;
    public float walkSpeed = 3.2f;

    [Header("Attacks")]
    public float attackCooldown = 1.4f;
    public float mandibleRange = 2.3f;
    public float slamRange = 3.6f;
    public float slamRadius = 3.6f;
    public float chargeMinRange = 4.0f;
    public float chargeMaxRange = 11f;
    public float chargeSpeed = 11f;
    public float chargeDuration = 0.5f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    // animation timings (seconds), matching the clips
    private const float MandibleHit = 0.25f;
    private const float MandibleLength = 0.50f;
    private const float ChargeWindup = 0.30f;
    private const float ChargeClipLength = 0.80f;
    private const float SlamImpact = 0.50f;
    private const float SlamLength = 0.80f;
    private const float DeathLength = 0.80f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private float chargeCooldown;
    private float slamCooldown;
    private int facing = 1;
    private bool walking;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        currentHealth = maxHealth;

        body = GetComponent<Rigidbody2D>();
        solids = GetComponentsInChildren<Collider2D>();

        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;

        cooldown = Random.Range(0.6f, 1.4f);
        chargeCooldown = Random.Range(1.5f, 3f);
        slamCooldown = Random.Range(2f, 4f);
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
        chargeCooldown -= Time.deltaTime;
        slamCooldown -= Time.deltaTime;

        if (animator != null)
            animator.SetBool("Walk", walking && !busy);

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

        // while attacking the brute plants its feet (the charge moves it itself)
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

        // far away, or far above / below it: stand still
        if (distance > detectionRange || Mathf.Abs(height) > 6f)
        {
            Stop();
            return;
        }

        if (cooldown <= 0f && TryAttack(distance))
            return;

        // lumber toward the player until close
        if (distance > mandibleRange * 0.8f)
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

    // =========================================================
    // ATTACKS
    // =========================================================

    private bool TryAttack(float distance)
    {
        // close: bite, or slam the ground
        if (distance <= mandibleRange)
        {
            if (slamCooldown <= 0f && Random.value < 0.4f)
                StartCoroutine(GroundSlam());
            else
                StartCoroutine(MandibleBite());

            return true;
        }

        if (distance <= slamRange && slamCooldown <= 0f && Random.value < 0.5f)
        {
            StartCoroutine(GroundSlam());
            return true;
        }

        // far: charge
        if (distance >= chargeMinRange && distance <= chargeMaxRange && chargeCooldown <= 0f)
        {
            StartCoroutine(Charge());
            return true;
        }

        return false;
    }

    private IEnumerator MandibleBite()
    {
        busy = true;
        walking = false;
        Stop();

        if (animator != null)
            animator.SetTrigger("Attack");

        yield return new WaitForSeconds(MandibleHit);

        // the mandibles close on whatever is in front of it
        if (!dead && player != null)
        {
            float dx = (player.position.x - transform.position.x) * facing;
            float dy = Mathf.Abs(player.position.y - transform.position.y);

            if (dx > -0.5f && dx <= mandibleRange + 0.5f && dy < 2.5f)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(mandibleDamage);
            }
        }

        yield return new WaitForSeconds(MandibleLength - MandibleHit + 0.1f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator Charge()
    {
        busy = true;
        walking = false;
        Stop();

        // lock the direction as the charge starts
        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Charge");

        // crouch...
        yield return new WaitForSeconds(ChargeWindup);

        // ...and rush (straight through the warrior, so the charge never shoves him)
        EnemyBodyBoundary.PassThroughPlayer(gameObject, true);
        // the rush is measured in DISTANCE (not time), so it covers the same ground at any frame rate
        float t = 0f;
        float startX = transform.position.x;
        float rushDistance = chargeSpeed * chargeDuration;
        bool hit = false;

        while (Mathf.Abs(transform.position.x - startX) < rushDistance && t < chargeDuration * 3f && !dead)
        {
            body.linearVelocity = new Vector2(facing * chargeSpeed, body.linearVelocity.y);

            if (!hit && player != null)
            {
                float dx = Mathf.Abs(player.position.x - transform.position.x);
                float dy = Mathf.Abs(player.position.y - transform.position.y);

                if (dx < 1.7f && dy < 2.2f)
                {
                    hit = true;

                    PlayerHealth health = player.GetComponent<PlayerHealth>();

                    if (health != null)
                        health.TakeDamage(chargeDamage);
                }
            }

            t += Time.deltaTime;
            yield return null;
        }

        Stop();
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        float rest = ChargeClipLength - ChargeWindup - chargeDuration;

        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        yield return new WaitForSeconds(0.4f);

        busy = false;
        cooldown = attackCooldown + 0.4f;
        chargeCooldown = 4.5f;
    }

    private IEnumerator GroundSlam()
    {
        busy = true;
        walking = false;
        Stop();

        if (animator != null)
            animator.SetTrigger("Slam");

        // it rears up...
        yield return new WaitForSeconds(SlamImpact);

        // ...and smashes down: the whole ground shakes
        if (!dead && player != null)
        {
            float dx = Mathf.Abs(player.position.x - transform.position.x);
            float feet = player.position.y - transform.position.y;

            // only things standing on the ground are hurt: jump to avoid it
            Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
            bool onGround = feet < 1.9f && (prb == null || Mathf.Abs(prb.linearVelocity.y) < 4f);

            if (dx <= slamRadius && onGround)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(slamDamage);
            }
        }

        yield return new WaitForSeconds(SlamLength - SlamImpact + 0.2f);

        busy = false;
        cooldown = attackCooldown + 0.3f;
        slamCooldown = 6f;
    }

    // =========================================================
    // HEALTH
    // =========================================================

    // Being hit never interrupts an attack (like the other enemies); it only flashes red.
    public void TakeDamage(float damage)
    {
        if (dead || damage <= 0f)
            return;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);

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

        // it lies still for a moment, then is gone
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
        Gizmos.DrawWireSphere(transform.position, slamRadius);
    }
}
