using System.Collections;
using UnityEngine;

// =============================================================
// SAND WRAITH
//
// A hooded spirit of the desert that floats above the ruins.
//
//   FLOATS       drifts through the air, keeping its distance
//   SAND BOLT    stops, casts, and throws a ball of sand at you
//   SANDSTORM    when you are close, it bursts into a whirling
//                sandstorm that hurts everything around it
//   PHANTOM DASH turns into a streak of sand and rushes through you
//
// Like the other enemies, being hit does NOT stop it from fighting.
// When it dies, it dissolves into a swirl of sand.
//
// The timings below match the animation clips (see SandWraithBuilder):
//   cast  7 frames at 12 fps  -> the bolt leaves the hand at 0.42 s
//   burst 6 frames at 10 fps  -> the sandstorm peaks at 0.40 s
//   dash  6 frames at 14 fps  -> the rush starts at 0.14 s
//   death 9 frames at 10 fps  -> 0.9 s
// =============================================================

public class SandWraithAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 70f;

    [Header("Damage")]
    public float boltDamage = 12f;
    public float burstDamage = 15f;
    public float dashDamage = 14f;

    [Header("Floating")]
    public float detectionRange = 16f;
    public float floatSpeed = 3.4f;
    public float preferredDistance = 8f;
    public float hoverHeight = 3.2f;
    public float bobAmount = 0.35f;

    [Header("Attacks")]
    public float attackCooldown = 2.2f;
    public float boltRange = 14f;
    public float boltSpeed = 9f;
    public float burstRange = 4.4f;
    public float burstRadius = 4.8f;
    public float dashRange = 11f;
    public float dashSpeed = 22f;
    public float dashDuration = 0.30f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public GameObject boltPrefab;
    public Sprite[] stormFrames;
    public Sprite[] trailFrames;

    // animation timings (seconds), matching the clips
    private const float CastRelease = 0.42f;
    private const float CastLength = 0.58f;
    private const float BurstPeak = 0.40f;
    private const float BurstLength = 0.60f;
    private const float DashWindup = 0.14f;
    private const float DashClipLength = 0.43f;
    private const float DeathLength = 0.90f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private int facing = 1;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;
    private float bobPhase;
    private bool moving;

    // 1 when the wraith is its original size (scale 2); bigger when scaled up
    private float Size { get { return transform.lossyScale.x / 2f; } }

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

        bobPhase = Random.Range(0f, 6.28f);
        cooldown = Random.Range(0.8f, 1.6f);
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
            animator.SetBool("Move", moving && !busy);

        // face the player (the pictures face right)
        if (spriteRenderer != null && player != null && !busy)
        {
            float dx = player.position.x - transform.position.x;

            if (Mathf.Abs(dx) > 0.2f)
                facing = dx > 0f ? 1 : -1;
        }

        if (spriteRenderer != null)
            spriteRenderer.flipX = facing < 0;
    }

    private void FixedUpdate()
    {
        if (dead || body == null)
            return;

        // while casting / bursting the wraith hangs in the air
        if (busy)
            return;

        float bob = Mathf.Sin(Time.time * 2.2f + bobPhase) * bobAmount;

        if (player == null)
        {
            body.linearVelocity = new Vector2(0f, bob);
            moving = false;
            return;
        }

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        if (distance > detectionRange)
        {
            body.linearVelocity = new Vector2(0f, bob);
            moving = false;
            return;
        }

        // keep a comfortable distance: come closer when far, back away when near
        float vx = 0f;
        float dx = Mathf.Abs(toPlayer.x);

        if (dx > preferredDistance + 1.2f)
            vx = Mathf.Sign(toPlayer.x) * floatSpeed;
        else if (dx < preferredDistance - 2.0f)
            vx = -Mathf.Sign(toPlayer.x) * floatSpeed * 0.7f;

        // float a little above the player's head height
        float targetY = player.position.y + hoverHeight;
        float vy = Mathf.Clamp((targetY - transform.position.y) * 2.5f, -floatSpeed, floatSpeed) + bob;

        body.linearVelocity = new Vector2(vx, vy);
        moving = Mathf.Abs(vx) > 0.2f || Mathf.Abs(vy) > 0.6f;

        if (cooldown <= 0f)
            ChooseAttack(distance);
    }

    // =========================================================
    // ATTACKS
    // =========================================================

    private void ChooseAttack(float distance)
    {
        float roll = Random.value;

        if (distance <= burstRange)
        {
            // close: a sandstorm, or rush through
            StartCoroutine(roll < 0.65f ? SandstormBurst() : PhantomDash());
        }
        else if (distance <= boltRange)
        {
            // far: throw a bolt, sometimes rush
            if (roll < 0.65f || distance > dashRange)
                StartCoroutine(SandBolt());
            else
                StartCoroutine(PhantomDash());
        }
    }

    private IEnumerator SandBolt()
    {
        busy = true;
        body.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetTrigger("Cast");

        yield return new WaitForSeconds(CastRelease);

        if (!dead && boltPrefab != null && player != null)
        {
            Vector3 hand = transform.position + new Vector3(facing * 1.1f * Size, 0.45f * Size, 0f);
            Vector2 aim = ((Vector2)(player.position + Vector3.up * 0.5f) - (Vector2)hand);

            GameObject bolt = Instantiate(boltPrefab, hand, Quaternion.identity);

            SandWraithBolt b = bolt.GetComponent<SandWraithBolt>();

            if (b != null)
            {
                b.damage = boltDamage;
                b.speed = boltSpeed;
                b.direction = aim;
            }
        }

        yield return new WaitForSeconds(CastLength - CastRelease + 0.1f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator SandstormBurst()
    {
        busy = true;
        body.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetTrigger("Burst");

        yield return new WaitForSeconds(BurstPeak);

        if (!dead)
        {
            SpawnStorm();

            // everything inside the storm is hurt
            if (player != null)
            {
                float d = Vector2.Distance(transform.position, player.position + Vector3.up * 0.4f);

                if (d <= burstRadius)
                {
                    PlayerHealth health = player.GetComponent<PlayerHealth>();

                    if (health != null)
                        health.TakeDamage(burstDamage);
                }
            }
        }

        yield return new WaitForSeconds(BurstLength - BurstPeak + 0.15f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator PhantomDash()
    {
        busy = true;
        body.linearVelocity = Vector2.zero;

        // aim at where the player is as the dash begins
        Vector2 aim = Vector2.right * facing;

        if (player != null)
        {
            aim = (Vector2)(player.position + Vector3.up * 0.4f) - (Vector2)transform.position;
            aim.y = Mathf.Clamp(aim.y, -aim.magnitude * 0.45f, aim.magnitude * 0.45f);
        }

        aim = aim.sqrMagnitude < 0.01f ? Vector2.right * facing : aim.normalized;

        if (Mathf.Abs(aim.x) > 0.1f)
            facing = aim.x > 0f ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Dash");

        // the wraith winds up and starts to blur...
        yield return new WaitForSeconds(DashWindup);

        // ...then rushes (straight through the warrior, so the dash never shoves him)
        EnemyBodyBoundary.PassThroughPlayer(gameObject, true);
        float t = 0f;
        float nextTrail = 0f;
        bool hit = false;

        while (t < dashDuration && !dead)
        {
            body.linearVelocity = aim * dashSpeed;

            if (t >= nextTrail)
            {
                SpawnTrail(aim);
                nextTrail = t + 0.1f;
            }

            if (!hit && player != null)
            {
                float d = Vector2.Distance(transform.position, player.position + Vector3.up * 0.4f);

                if (d < 1.5f * Size)
                {
                    hit = true;

                    PlayerHealth health = player.GetComponent<PlayerHealth>();

                    if (health != null)
                        health.TakeDamage(dashDamage);
                }
            }

            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = Vector2.zero;
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        float rest = DashClipLength - DashWindup - dashDuration;

        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        yield return new WaitForSeconds(0.25f);

        busy = false;
        cooldown = attackCooldown + 0.6f;
    }

    // =========================================================
    // EFFECTS
    // =========================================================

    private void SpawnStorm()
    {
        if (stormFrames == null || stormFrames.Length == 0)
            return;

        GameObject storm = new GameObject("Sandstorm");
        storm.transform.position = transform.position;

        // the frames are about 1.7 units wide; the storm should cover the burst radius
        float scale = (burstRadius * 2f) / 1.7f;
        storm.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = storm.AddComponent<SpriteRenderer>();
        sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 1 : 3;

        FrameAnimation anim = storm.AddComponent<FrameAnimation>();
        anim.Setup(stormFrames, 9f, false, true, false);
    }

    private void SpawnTrail(Vector2 direction)
    {
        if (trailFrames == null || trailFrames.Length == 0)
            return;

        GameObject trail = new GameObject("Dash Trail");

        // a little behind the wraith, lined up with the dash
        trail.transform.position = transform.position - (Vector3)(direction * 1.0f * Size);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // the trail pictures are drawn pointing right
        trail.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        trail.transform.localScale = new Vector3(1.5f * Size, 1.5f * Size, 1f);

        SpriteRenderer sr = trail.AddComponent<SpriteRenderer>();
        sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 1 : 1;

        FrameAnimation anim = trail.AddComponent<FrameAnimation>();
        anim.Setup(trailFrames, 10f, false, true, true);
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

        spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);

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
        Gizmos.DrawWireSphere(transform.position, burstRadius);
    }
}
