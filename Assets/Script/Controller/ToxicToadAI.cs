using System.Collections;
using UnityEngine;

// =============================================================
// TOXIC TOAD
//
// A bloated swamp toad that hops after you and fights with poison.
//
//   HOPS          bounds toward you
//   NOTICES YOU   the first time it sees you it swells and glows
//   TOXIC SPIT    spits a glob of poison that splatters (and leaves
//                 a small puddle where it hits the ground)
//   POISON LEAP   crouches, jumps through the air onto you, and lands
//                 in a puddle of poison
//   TOXIC SPLASH  when you are close it swells up and erupts, hurting
//                 everything around it, and leaves a puddle
//
// POISON PUDDLES stay for a few seconds and hurt anyone standing in
// them, so step out quickly.
//
// Like the other enemies, being hit does NOT stop it from fighting.
// When it dies it melts into slime.
//
// The timings below match the animation clips (see ToxicToadBuilder):
//   notice  4 frames at 10 fps  -> 0.40 s
//   spit    6 frames at 10 fps  -> the glob leaves at 0.45 s
//   leap    crouch 0.17 s, then it flies until it touches down;
//           landing 3 frames at 12 fps -> 0.25 s
//   splash  8 frames at 10 fps  -> it erupts at 0.50 s
//   death   7 frames at 10 fps  -> 0.70 s
// =============================================================

public class ToxicToadAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 55f;

    [Header("Damage")]
    public float spitDamage = 10f;
    public float leapDamage = 14f;
    public float splashDamage = 12f;
    public float puddleDamage = 4f;

    [Header("Moving")]
    public float detectionRange = 15f;
    public float hopSpeed = 3.6f;
    public float preferredDistance = 5.5f;

    [Header("Attacks")]
    public float attackCooldown = 1.8f;
    public float spitRange = 12f;
    public float spitSpeed = 8.5f;
    public float leapMinRange = 4f;
    public float leapMaxRange = 9f;
    public float splashRange = 3.2f;
    public float splashRadius = 3.2f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public GameObject spitPrefab;
    public Sprite[] puddleFrames;
    public Sprite[] splashFrames;
    public Sprite[] glowFrames;

    // animation timings (seconds), matching the clips
    private const float PrepareLength = 0.40f;
    private const float SpitRelease = 0.45f;
    private const float SpitLength = 0.60f;
    private const float LeapCrouch = 0.17f;
    private const float LandLength = 0.25f;
    private const float SplashPeak = 0.50f;
    private const float SplashLength = 0.80f;
    private const float DeathLength = 0.70f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private bool noticed;
    private float cooldown;
    private int facing = 1;
    private bool hopping;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;

    // 1 at the size the toad was designed at (scale 2.3)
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
            animator.SetBool("Run", hopping && !busy);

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

        // far away, or far above / below it: stay put
        if (distance > detectionRange || Mathf.Abs(height) > 7f)
        {
            Stop();
            return;
        }

        // the first time it sees you, it swells up and glows
        if (!noticed)
        {
            noticed = true;
            StartCoroutine(Notice());
            return;
        }

        if (cooldown <= 0f && TryAttack(distance, height))
            return;

        // hop toward the player until it is a fair distance away
        if (distance > preferredDistance)
        {
            body.linearVelocity = new Vector2(Mathf.Sign(toPlayer.x) * hopSpeed, body.linearVelocity.y);
            hopping = true;
        }
        else
        {
            Stop();
        }
    }

    private void Stop()
    {
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        hopping = false;
    }

    // =========================================================
    // ATTACKS
    // =========================================================

    private bool TryAttack(float distance, float height)
    {
        float roll = Random.value;

        // close: erupt in a toxic splash
        if (distance <= splashRange)
        {
            StartCoroutine(ToxicSplash());
            return true;
        }

        // medium: leap onto the player, or spit
        if (distance >= leapMinRange && distance <= leapMaxRange && Mathf.Abs(height) < 2.5f && roll < 0.4f)
        {
            StartCoroutine(PoisonLeap());
            return true;
        }

        if (distance <= spitRange)
        {
            StartCoroutine(ToxicSpit());
            return true;
        }

        return false;
    }

    private IEnumerator Notice()
    {
        busy = true;
        hopping = false;
        Stop();

        if (animator != null)
            animator.SetTrigger("Prepare");

        SpawnGlow();

        yield return new WaitForSeconds(PrepareLength);

        busy = false;
        cooldown = 0.5f;
    }

    private IEnumerator ToxicSpit()
    {
        busy = true;
        hopping = false;
        Stop();

        if (animator != null)
            animator.SetTrigger("Spit");

        yield return new WaitForSeconds(SpitRelease);

        if (!dead && spitPrefab != null && player != null)
        {
            Vector3 mouth = transform.position + new Vector3(facing * 1.0f * Size, 0.9f * Size, 0f);
            Vector2 aim = (Vector2)(player.position + Vector3.up * 0.5f) - (Vector2)mouth;

            GameObject glob = Instantiate(spitPrefab, mouth, Quaternion.identity);
            ToxicSpitBolt bolt = glob.GetComponent<ToxicSpitBolt>();

            if (bolt != null)
            {
                bolt.damage = spitDamage;
                bolt.speed = spitSpeed;
                bolt.direction = aim;
                bolt.splashFrames = splashFrames;
                bolt.puddleFrames = puddleFrames;
                bolt.puddleDamage = puddleDamage;
            }
        }

        yield return new WaitForSeconds(SpitLength - SpitRelease + 0.1f);

        busy = false;
        cooldown = attackCooldown;
    }

    private IEnumerator PoisonLeap()
    {
        busy = true;
        hopping = false;
        Stop();

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Leap");

        // it crouches...
        yield return new WaitForSeconds(LeapCrouch);

        // ...and jumps toward where the warrior stands
        float dx = player != null ? player.position.x - transform.position.x : facing * 5f;
        float distance = Mathf.Clamp(Mathf.Abs(dx), 3f, leapMaxRange);
        float flight = 0.8f;
        float gravity = Mathf.Abs(Physics2D.gravity.y * body.gravityScale);

        // it flies straight through the warrior, so the leap never shoves him
        EnemyBodyBoundary.PassThroughPlayer(gameObject, true);
        body.linearVelocity = new Vector2(Mathf.Sign(dx) * distance / flight, gravity * flight * 0.5f);

        // in the air until it touches down
        yield return new WaitForSeconds(0.2f);

        float t = 0f;

        while (t < 2.0f && !dead)
        {
            if (Grounded() && body.linearVelocity.y <= 0.5f)
                break;

            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        if (animator != null)
            animator.SetTrigger("Land");

        // the landing hurts, and leaves a puddle
        if (!dead)
        {
            if (player != null)
            {
                float lx = Mathf.Abs(player.position.x - transform.position.x);
                float ly = Mathf.Abs(player.position.y - transform.position.y);

                if (lx < 2.4f * Size && ly < 2.2f)
                {
                    PlayerHealth health = player.GetComponent<PlayerHealth>();

                    if (health != null)
                        health.TakeDamage(leapDamage);
                }
            }

            SpawnPuddle(transform.position, puddleFrames, puddleDamage, 2.0f * Size, 4f);
        }

        yield return new WaitForSeconds(LandLength + 0.15f);

        busy = false;
        cooldown = attackCooldown + 0.4f;
    }

    private IEnumerator ToxicSplash()
    {
        busy = true;
        hopping = false;
        Stop();

        if (animator != null)
            animator.SetTrigger("Splash");

        // it swells up...
        yield return new WaitForSeconds(SplashPeak);

        // ...and erupts
        if (!dead)
        {
            SpawnSplash(transform.position, splashFrames, 3.0f * Size);
            SpawnPuddle(transform.position, puddleFrames, puddleDamage, 2.4f * Size, 4f);

            if (player != null)
            {
                float dx = Mathf.Abs(player.position.x - transform.position.x);
                float dy = player.position.y - transform.position.y;

                // only things on the ground nearby are hurt: a high jump avoids it
                if (dx <= splashRadius && dy < 2.2f)
                {
                    PlayerHealth health = player.GetComponent<PlayerHealth>();

                    if (health != null)
                        health.TakeDamage(splashDamage);
                }
            }
        }

        yield return new WaitForSeconds(SplashLength - SplashPeak + 0.15f);

        busy = false;
        cooldown = attackCooldown + 0.3f;
    }

    // is there solid ground right under its feet?
    private bool Grounded()
    {
        if (solids == null || solids.Length == 0 || solids[0] == null)
            return false;

        Bounds b = solids[0].bounds;
        Vector2 origin = new Vector2(b.center.x, b.min.y + 0.05f);

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 0.25f);

        foreach (RaycastHit2D hit in hits)
        {
            Collider2D c = hit.collider;

            if (c == null || c.isTrigger || c.transform.IsChildOf(transform))
                continue;

            if (c.CompareTag("Player") || c.CompareTag("Enemy") || c.gameObject.layer == LayerMask.NameToLayer("Enemy"))
                continue;

            return true;
        }

        return false;
    }

    // =========================================================
    // EFFECTS (also used by the spit)
    // =========================================================

    public static void SpawnSplash(Vector3 position, Sprite[] frames, float scale)
    {
        if (frames == null || frames.Length == 0)
            return;

        GameObject splash = new GameObject("Toxic Splash");
        splash.transform.position = position;
        splash.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = splash.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 4;

        FrameAnimation anim = splash.AddComponent<FrameAnimation>();
        anim.Setup(frames, 8f, false, true, false);
    }

    public static void SpawnPuddle(Vector3 position, Sprite[] frames, float damage, float scale, float lifetime)
    {
        if (frames == null || frames.Length == 0)
            return;

        GameObject puddle = new GameObject("Poison Puddle");
        puddle.transform.position = position;
        puddle.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = puddle.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 3;

        BoxCollider2D box = puddle.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.9f, 0.45f);
        box.offset = new Vector2(0f, 0.22f);

        PoisonPuddle poison = puddle.AddComponent<PoisonPuddle>();
        poison.frames = frames;
        poison.damage = damage;
        poison.lifetime = lifetime;
    }

    private void SpawnGlow()
    {
        if (glowFrames == null || glowFrames.Length == 0)
            return;

        GameObject glow = new GameObject("Threat Glow");
        glow.transform.position = transform.position + new Vector3(0f, 0.9f * Size, 0f);
        glow.transform.localScale = new Vector3(3.2f * Size, 3.2f * Size, 1f);

        SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
        sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 1 : 1;

        FrameAnimation anim = glow.AddComponent<FrameAnimation>();
        anim.Setup(glowFrames, 7f, false, true, true);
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

        // it melts into slime, which lies there a moment before it is gone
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
        Gizmos.DrawWireSphere(transform.position, splashRadius);
    }
}
