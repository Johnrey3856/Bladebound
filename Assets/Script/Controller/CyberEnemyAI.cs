using System.Collections;
using UnityEngine;

// =============================================================
// CYBER ENEMIES  (Level 12)
//
// One script, two enemies (pick the KIND on the prefab):
//
//   CYBER NINJA NEON   a fast blade assassin. It runs at you, and from
//                      a distance it CYBER-DASHES to close the gap, then
//                      cuts with an ENERGY SLASH (one cut) or a DOUBLE
//                      SLASH (two cuts). It guards its platform and never
//                      walks off the edge.
//
//   CYBER COMBAT DRONE a flying gun drone. It hovers above the arena,
//                      keeps its distance and fires PLASMA SHOTS at you
//                      (and a 3-round BURST FIRE when it is damaged).
//                      The shots fly straight - move or jump to dodge.
//
// Like the other enemies, being hit does NOT stop an attack (it only
// flashes). The timings below match the animation clips
// (see CyberMonsterBuilder).
// =============================================================

public enum CyberKind
{
    NinjaNeon,
    CombatDrone
}

public class CyberEnemyAI : MonoBehaviour
{
    public CyberKind kind = CyberKind.NinjaNeon;

    [Header("Health")]
    public float maxHealth = 70f;

    [Header("Attack")]
    public float damage = 16f;
    public float attackRange = 3f;        // ninja: how close to start a slash
    public float attackCooldown = 1.6f;

    [Header("Moving")]
    public float detectionRange = 14f;
    public float walkSpeed = 4.5f;
    public float dashSpeed = 16f;

    [Header("Drone shots")]
    public GameObject boltPrefab;
    public float boltSpeed = 10f;
    public float boltScale = 1.6f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private float lastHitFlash;
    private int facing = 1;
    private bool moving;
    private bool engaged;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;
    private Vector3 home;

    // how hard it is to push around (see EnemyBodyBoundary)
    public static float BodyResistance(GameObject enemy)
    {
        CyberEnemyAI ai = enemy.GetComponent<CyberEnemyAI>();

        if (ai != null && ai.kind == CyberKind.CombatDrone)
            return 0.15f;

        return 0.18f;   // the ninja is heavy: it gives way slowly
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

        cooldown = Random.Range(0.6f, 1.4f);
    }

    private void Start()
    {
        home = transform.position;
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");

        if (found != null)
            player = found.transform;
    }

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

        if (kind == CyberKind.CombatDrone)
            DroneMove();
        else
            NinjaMove();
    }

    // =========================================================
    // NINJA
    // =========================================================

    private void NinjaMove()
    {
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
        bool level = Mathf.Abs(height) < 2.8f;

        if (!near)
        {
            Stop();
            return;
        }

        float dir = Mathf.Sign(toPlayer.x);

        if (cooldown <= 0f && level)
        {
            if (distance <= attackRange)
            {
                StartCoroutine(Slash(Random.value < 0.4f));
                return;
            }

            if (distance > 5f && distance <= 11f && GroundAhead(dir))
            {
                StartCoroutine(Dash());
                return;
            }
        }

        // run toward the player until close (never off the edge of a platform)
        if (distance > attackRange * 0.75f && GroundAhead(dir))
        {
            body.linearVelocity = new Vector2(dir * walkSpeed, body.linearVelocity.y);
            moving = true;
        }
        else
        {
            Stop();
        }
    }

    private void Stop()
    {
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        moving = false;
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

    private bool InFront(float reach, float back)
    {
        if (player == null)
            return false;

        float dx = (player.position.x - transform.position.x) * facing;
        float feet = player.position.y - transform.position.y;

        return dx > -back && dx <= reach && Mathf.Abs(feet) < 2.8f;
    }

    private void HurtPlayer(float amount)
    {
        if (player == null)
            return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();

        if (health != null)
            health.TakeDamage(amount);
    }

    // Energy Slash: one cut (hit on frame 4 of 7 at 12 fps).
    // Double Slash: two cuts (frames 5 and 6 of 7 at 12 fps).
    private IEnumerator Slash(bool doubleCut)
    {
        busy = true;
        moving = false;
        Stop();

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger(doubleCut ? "Double" : "Slash");

        if (!doubleCut)
        {
            yield return new WaitForSeconds(0.29f);

            if (!dead && InFront(attackRange + 0.3f, 0.6f))
                HurtPlayer(damage);

            yield return new WaitForSeconds(0.38f);
        }
        else
        {
            yield return new WaitForSeconds(0.37f);

            if (!dead && InFront(attackRange + 0.3f, 0.6f))
                HurtPlayer(damage * 0.7f);

            yield return new WaitForSeconds(0.09f);

            if (!dead && InFront(attackRange + 0.4f, 0.6f))
                HurtPlayer(damage * 0.7f);

            yield return new WaitForSeconds(0.28f);
        }

        busy = false;
        cooldown = attackCooldown;
    }

    // Cyber Dash: shoots across the gap, then cuts right away.
    private IEnumerator Dash()
    {
        busy = true;
        moving = false;

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger("Dash");

        yield return new WaitForSeconds(0.14f);   // crouch before the burst

        float t = 0f;

        while (t < 0.3f && !dead)
        {
            if (!GroundAhead(facing))
                break;

            body.linearVelocity = new Vector2(facing * dashSpeed, body.linearVelocity.y);
            t += Time.fixedDeltaTime;

            yield return new WaitForFixedUpdate();
        }

        Stop();

        yield return new WaitForSeconds(0.2f);   // the dash clip finishes

        busy = false;

        // close enough now: cut straight away
        if (!dead && player != null && Mathf.Abs(player.position.x - transform.position.x) <= attackRange + 0.6f)
        {
            cooldown = 0f;
            StartCoroutine(Slash(false));
            yield break;
        }

        cooldown = attackCooldown * 0.6f;
    }

    // =========================================================
    // DRONE
    // =========================================================

    private void DroneMove()
    {
        if (busy)
        {
            body.linearVelocity = Vector2.Lerp(body.linearVelocity, Vector2.zero, 0.15f);
            return;
        }

        float t = Time.time + home.x * 0.37f;
        Vector2 target;

        engaged = false;

        if (player != null)
        {
            float dx = player.position.x - transform.position.x;
            float dy = player.position.y - transform.position.y;
            engaged = Mathf.Abs(dx) <= detectionRange && Mathf.Abs(dy) <= 9f;
        }

        if (engaged)
        {
            // hover above and beside the player, never right on top of it
            float side = transform.position.x >= player.position.x ? 1f : -1f;
            float tx = player.position.x + side * 5.5f;
            float ty = player.position.y + 2.2f + Mathf.Sin(t * 2f) * 0.3f;

            tx = Mathf.Clamp(tx, home.x - 16f, home.x + 16f);
            ty = Mathf.Clamp(ty, home.y - 4f, home.y + 6f);
            target = new Vector2(tx, ty);
        }
        else
        {
            target = new Vector2(home.x + Mathf.Sin(t * 0.6f) * 3.5f, home.y + Mathf.Sin(t * 1.7f) * 0.4f);
        }

        Vector2 want = Vector2.ClampMagnitude((target - (Vector2)transform.position) * 2f, walkSpeed);
        body.linearVelocity = Vector2.Lerp(body.linearVelocity, want, 0.12f);
        moving = body.linearVelocity.magnitude > 0.8f;

        if (engaged && cooldown <= 0f && Mathf.Abs(player.position.x - transform.position.x) <= 12f)
        {
            bool burst = currentHealth < maxHealth * 0.6f && Random.value < 0.6f;
            StartCoroutine(Shoot(burst));
        }
    }

    private Vector3 Muzzle()
    {
        float s = Mathf.Abs(transform.localScale.x);
        return transform.position + new Vector3(facing * 0.55f * s, 0.5f * s, 0f);
    }

    private void FireBolt(float amount)
    {
        if (boltPrefab == null || player == null)
            return;

        Vector3 from = Muzzle();
        Vector2 aim = (Vector2)(player.position + Vector3.up * 0.2f) - (Vector2)from;

        GameObject b = Instantiate(boltPrefab, from, Quaternion.identity);
        b.transform.localScale = Vector3.one * boltScale;

        SandWraithBolt bolt = b.GetComponent<SandWraithBolt>();

        if (bolt != null)
        {
            bolt.damage = amount;
            bolt.speed = boltSpeed;
            bolt.direction = aim;
        }
    }

    // Plasma Shot (the 4th of 5 frames fires, 10 fps) or Burst Fire (3 rounds).
    private IEnumerator Shoot(bool burst)
    {
        busy = true;
        moving = false;

        if (player != null)
            facing = player.position.x > transform.position.x ? 1 : -1;

        if (animator != null)
            animator.SetTrigger(burst ? "Burst" : "Shoot");

        yield return new WaitForSeconds(0.3f);

        if (!dead)
            FireBolt(burst ? damage * 0.7f : damage);

        if (burst)
        {
            yield return new WaitForSeconds(0.11f);

            if (!dead)
                FireBolt(damage * 0.7f);

            yield return new WaitForSeconds(0.11f);

            if (!dead)
                FireBolt(damage * 0.7f);

            yield return new WaitForSeconds(0.2f);
        }
        else
        {
            yield return new WaitForSeconds(0.25f);
        }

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

        if (kind == CyberKind.CombatDrone)
            StartCoroutine(DroneVanish());
        else
            EnemyCorpse.Leave(gameObject);   // the ninja's body stays on the platform
    }

    // the drone explodes (5 frames at 8 fps) and its wreck fades away
    private IEnumerator DroneVanish()
    {
        yield return new WaitForSeconds(0.65f);

        float t = 0f;

        while (t < 0.5f)
        {
            t += Time.deltaTime;

            if (spriteRenderer != null)
            {
                Color c = baseColor;
                c.a = 1f - Mathf.Clamp01(t / 0.5f);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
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
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
