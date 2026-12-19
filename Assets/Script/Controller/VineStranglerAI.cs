using System.Collections;
using UnityEngine;

// =============================================================
// VINE STRANGLER
//
// A huge, slow, vine-covered brute of the swamp.
//
//   WALKS         lumbers toward you
//   VINE WHIP     it winds up, then lashes a long vine straight out at
//                 chest height. JUMP over it!
//   ROOT SNARE    it stomps, a crack appears at YOUR feet as a warning,
//                 then roots burst out of the ground there. If you are still
//                 standing on the crack you are hurt and rooted in place.
//                 MOVE away before the roots come!
//   VINE GRAB     the vine shoots out, grabs you and yanks you in close
//
// Like the other enemies, being hit does NOT stop it from fighting.
// When it dies it collapses into a heap of vines.
//
// The timings below match the animation clips (see VineStranglerBuilder):
//   prep    6 frames at 12 fps -> 0.50 s (the wind-up before whip and grab)
//   whip    6 frames at 12 fps -> the vine is out at 0.25 s
//   snare   4 frames at 8 fps  -> 0.50 s (it stomps at 0.125 s)
//   grab    6 frames at 12 fps -> the vine is out at 0.25 s
//   death   5 frames at 8 fps  -> 0.625 s
// =============================================================

public class VineStranglerAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 120f;

    [Header("Damage")]
    public float whipDamage = 14f;
    public float snareDamage = 12f;
    public float grabDamage = 10f;

    [Header("Moving")]
    public float detectionRange = 14f;
    public float walkSpeed = 2.0f;

    [Header("Attacks")]
    public float attackCooldown = 2.0f;
    public float whipReach = 7.3f;          // how far the vine reaches (at the size it was designed)
    public float whipHeight = 1.5f;         // how high above its feet the vine lashes
    public float grabReach = 5.2f;
    public float snareRadius = 1.6f;
    public float snareWarning = 0.75f;      // seconds between the crack appearing and the roots erupting
    public float rootedTime = 1.0f;
    public float slowTime = 2.0f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Sprite[] rootFrames;
    public Sprite crackSprite;
    public Sprite rootHoldSprite;
    public Sprite grabPullSprite;

    // animation timings (seconds), matching the clips
    private const float PrepLength = 0.50f;
    private const float StrikeTime = 0.25f;
    private const float WhipLength = 0.50f;
    private const float GrabLength = 0.50f;
    private const float SnareStomp = 0.125f;
    private const float SnareLength = 0.50f;
    private const float DeathLength = 0.625f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private int facing = 1;
    private bool walking;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;

    // 1 at the size the strangler was designed at (scale 2.3)
    private float Size { get { return transform.lossyScale.x / 2.3f; } }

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

        cooldown = Random.Range(1.0f, 2.0f);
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
        if (dead || body == null || busy)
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
        if (distance > detectionRange || Mathf.Abs(height) > 7f)
        {
            Stop();
            return;
        }

        if (cooldown <= 0f && TryAttack(distance, height))
            return;

        // lumber toward the player until it is within whip range
        if (distance > whipReach * Size * 0.55f)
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

    private bool TryAttack(float distance, float height)
    {
        float roll = Random.value;
        float whip = whipReach * Size;
        float grab = grabReach * Size;

        // the ground attacks need the warrior on about the same level
        bool level = Mathf.Abs(height) < 2.5f;

        if (distance <= 2.5f * Size)
        {
            // close: whip, or snare
            StartCoroutine(roll < 0.6f ? VineWhip() : RootSnare());
            return true;
        }

        if (distance <= grab && level)
        {
            if (roll < 0.35f)
                StartCoroutine(VineGrab());
            else if (roll < 0.70f)
                StartCoroutine(VineWhip());
            else
                StartCoroutine(RootSnare());

            return true;
        }

        if (distance <= whip && level)
        {
            StartCoroutine(roll < 0.5f ? VineWhip() : RootSnare());
            return true;
        }

        if (distance <= detectionRange)
        {
            StartCoroutine(RootSnare());
            return true;
        }

        return false;
    }

    // the wind-up: the strangler tenses, its vines writhe (the "attack preparation" frames)
    private IEnumerator WindUp()
    {
        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Prep");

        yield return new WaitForSeconds(PrepLength - 0.02f);
    }

    private IEnumerator VineWhip()
    {
        busy = true;
        walking = false;
        Stop();

        yield return WindUp();

        if (animator != null)
            animator.SetTrigger("Whip");

        yield return new WaitForSeconds(StrikeTime + 0.02f);

        // the vine is out: it lashes straight along the ground-level of its chest
        if (!dead && player != null)
        {
            Collider2D pc = player.GetComponent<Collider2D>();
            float vineY = transform.position.y + whipHeight * Size;
            float dx = (player.position.x - transform.position.x) * facing;

            // is the vine at the height of the warrior's body? (jump over it!)
            bool atHeight = pc != null && vineY >= pc.bounds.min.y - 0.1f && vineY <= pc.bounds.max.y + 0.1f;

            if (dx > 0.3f && dx <= whipReach * Size && atHeight)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();

                if (health != null)
                    health.TakeDamage(whipDamage);
            }
        }

        yield return new WaitForSeconds(WhipLength - StrikeTime + 0.15f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator VineGrab()
    {
        busy = true;
        walking = false;
        Stop();

        yield return WindUp();

        if (animator != null)
            animator.SetTrigger("Grab");

        yield return new WaitForSeconds(StrikeTime + 0.02f);

        // the vine is out: if it catches the warrior, it yanks him in
        if (!dead && player != null)
        {
            float dx = (player.position.x - transform.position.x) * facing;
            float dy = Mathf.Abs(player.position.y - transform.position.y);

            if (dx > 0.3f && dx <= grabReach * Size && dy < 2.5f)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                PlayerController controller = player.GetComponent<PlayerController>();

                if (health != null)
                    health.TakeDamage(grabDamage);

                if (controller != null)
                {
                    // pulled to just in front of the strangler over 0.35 s
                    float pullDistance = Mathf.Max(0f, dx - 1.8f * Size);
                    float speed = pullDistance / 0.35f;
                    controller.ApplyKnockback(new Vector2(-facing * speed, 3.5f), 0.35f);
                }

                SpawnEffect(grabPullSprite, player.position + Vector3.down * 0.9f, 1.3f, 0.6f, true);
            }
        }

        yield return new WaitForSeconds(GrabLength - StrikeTime + 0.15f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator RootSnare()
    {
        busy = true;
        walking = false;
        Stop();

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Snare");

        yield return new WaitForSeconds(SnareStomp);

        // a crack opens at the warrior's feet: a WARNING. Move away!
        Vector3 target = transform.position;

        if (player != null)
        {
            Collider2D pc = player.GetComponent<Collider2D>();
            float feetY = pc != null ? pc.bounds.min.y : player.position.y;
            target = new Vector3(player.position.x, feetY, 0f);
        }

        GameObject crack = SpawnEffect(crackSprite, target, 1.1f * Size, snareWarning, true);

        if (crack != null)
        {
            SpriteRenderer csr = crack.GetComponent<SpriteRenderer>();

            if (csr != null)
                csr.color = new Color(1f, 0.55f, 0.35f, 0.9f);

            FloatBob pulse = crack.AddComponent<FloatBob>();
            pulse.amplitude = 0f;
            pulse.pulse = 0.12f;
            pulse.speed = 9f;
        }

        yield return new WaitForSeconds(snareWarning);

        // the roots burst out of the ground there
        if (!dead)
        {
            SpawnRootEruption(target);

            if (player != null)
            {
                Collider2D pc = player.GetComponent<Collider2D>();
                float feetY = pc != null ? pc.bounds.min.y : player.position.y;
                float dx = Mathf.Abs(player.position.x - target.x);
                float dy = Mathf.Abs(feetY - target.y);

                // still standing on the crack? (a jump or a run avoids it)
                if (dx <= snareRadius * Size && dy < 1.4f)
                {
                    PlayerHealth health = player.GetComponent<PlayerHealth>();
                    PlayerController controller = player.GetComponent<PlayerController>();

                    if (health != null)
                        health.TakeDamage(snareDamage);

                    if (controller != null)
                    {
                        // rooted in place for a moment, then slowed
                        controller.ApplyKnockback(new Vector2(0f, 0f), rootedTime);
                        controller.ApplySlow(slowTime);
                    }

                    SpawnEffect(rootHoldSprite, new Vector3(player.position.x, target.y, 0f), 1.2f * Size, rootedTime, false);
                }
            }
        }

        yield return new WaitForSeconds(0.4f);

        busy = false;
        cooldown = attackCooldown + 0.3f;
    }

    // =========================================================
    // EFFECTS
    // =========================================================

    // a picture that appears at a position (its bottom-centre) and goes away after a time
    private GameObject SpawnEffect(Sprite sprite, Vector3 position, float scale, float lifetime, bool inFront)
    {
        if (sprite == null)
            return null;

        GameObject fx = new GameObject(sprite.name);
        fx.transform.position = position;
        fx.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = inFront ? 4 : 3;

        Destroy(fx, lifetime);

        return fx;
    }

    private void SpawnRootEruption(Vector3 position)
    {
        if (rootFrames == null || rootFrames.Length == 0)
            return;

        GameObject roots = new GameObject("Root Eruption");
        roots.transform.position = position;
        float scale = 1.5f * Size;
        roots.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = roots.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 4;

        FrameAnimation anim = roots.AddComponent<FrameAnimation>();
        anim.Setup(rootFrames, 6f, false, true, false);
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

        spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);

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

        // it lies there a moment as a heap of vines, then is gone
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

        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position + Vector3.up * whipHeight * Size, transform.position + Vector3.up * whipHeight * Size + Vector3.right * whipReach * Size);
    }
}
