using System.Collections;
using UnityEngine;

// =============================================================
// GRAVEYARD ENEMIES  (Level 9)
//
//   GRAVE KNIGHT   a heavy armoured guard that walks at you
//       Sword Slash     a quick cut with a purple arc
//       Overhead Cleave a slow, heavy chop that sends a flame up from the ground
//       Guard           raises its shield and takes much less damage
//
//   COFFIN MIMIC   a coffin that lies still until you come close
//       Wake / Reveal   it opens and shows what is inside
//       Hop             it chases you in big hops
//       Lunge           a fast dash at you
//       Coffin Slam     it jumps up and crashes down with a shockwave
//       Bone Burst      it opens and sprays bones
//
//   SOUL LANTERN   a floating lantern full of trapped souls
//       Soul Bolt       one fast soul
//       Triple Bolt     three souls in a fan
//       Soul Drain      a beam that hurts while it touches you
//       Teleport        it vanishes in smoke and appears somewhere else
//
// Like the other enemies, being hit never stops an attack. The size of
// the picture is set by the animation clips (see GraveEnemyBuilder).
// =============================================================

public partial class GraveEnemyAI : MonoBehaviour
{
    public enum Kind { Knight, Mimic, Lantern, Jaguar, Guardian, Crawler, Turtle, Serpent }

    [Header("Who")]
    public Kind kind = Kind.Knight;

    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Senses & movement")]
    public float detectionRange = 14f;
    public float moveSpeed = 2.6f;
    public float attackRange = 2.8f;
    public float preferredDistance = 6f;
    public float hoverHeight = 2.6f;
    public float attackCooldown = 2f;

    [Header("Damage")]
    public float slashDamage = 12f;
    public float heavyDamage = 22f;
    public float lungeDamage = 14f;
    public float slamDamage = 18f;
    public float bigScale = 1f;
    public float boneDamage = 8f;
    public float boltDamage = 10f;
    public float drainDamage = 4f;       // per tick (5 ticks a second)
    [Range(0f, 1f)] public float guardTakes = 0.3f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer sprite;
    public Sprite fxSlash;
    public Sprite fxHeavy;
    public Sprite fxImpact;
    public Sprite fxShock;
    public Sprite fxBurst;
    public Sprite fxFire;
    public Sprite fxGuard;
    public Sprite fxBone;
    public Sprite fxDust;
    public Sprite fxSlam;
    public Sprite fxBolt;
    public Sprite fxBoltImpact;
    public Sprite fxBeam;
    public Sprite fxSmoke;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private bool aware;
    private bool awake;            // mimic only: has it opened yet
    private bool guarding;
    private float cooldown;
    private float hurtTimer;
    private int facing = 1;
    private float bobPhase;
    private bool movingAnim;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D bodyCol;
    private Vector2 home;
    private LayerMask groundMask;

    private string P { get { return kind == Kind.Knight ? "gk_" : (kind == Kind.Mimic ? "cm_" : (kind == Kind.Jaguar ? "jw_" : (kind == Kind.Guardian ? "tg_" : (kind == Kind.Crawler ? "bc_" : (kind == Kind.Turtle ? "lt_" : (kind == Kind.Serpent ? "ls_" : "sl_")))))); } }

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        currentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();
        bodyCol = GetComponent<Collider2D>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        bobPhase = Random.Range(0f, 6.28f);
        cooldown = Random.Range(0.8f, 1.5f);
        groundMask = LayerMask.GetMask("Ground");
    }

    private void Start()
    {
        home = transform.position;
        PlayState(P + "Idle");
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");

        if (found != null)
            player = found.transform;
    }

    private Vector2 PlayerCenter()
    {
        if (player == null)
            return transform.position;

        Collider2D c = player.GetComponentInChildren<Collider2D>();
        return c != null ? (Vector2)c.bounds.center : (Vector2)player.position;
    }

    private float FeetY()
    {
        return bodyCol != null ? bodyCol.bounds.min.y : transform.position.y - 1f;
    }

    private void PlayState(string state)
    {
        if (animator != null)
            animator.Play(state, 0, 0f);
    }

    private float ClipLength(string state)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return 0.5f;

        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
            if (c.name == state)
                return c.length;

        return 0.5f;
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
        hurtTimer -= Time.deltaTime;

        if (player != null && !busy && (kind != Kind.Mimic || awake))
        {
            float dx = player.position.x - transform.position.x;

            if (Mathf.Abs(dx) > 0.3f)
                facing = dx > 0f ? 1 : -1;
        }

        if (sprite != null)
            sprite.flipX = facing < 0;
    }

    private bool GroundAhead(float distance)
    {
        Vector2 from = new Vector2(transform.position.x + facing * distance, FeetY() + 0.3f);
        return Physics2D.Raycast(from, Vector2.down, 1.6f, groundMask).collider != null;
    }

    private bool Grounded()
    {
        Vector2 from = new Vector2(transform.position.x, FeetY() + 0.1f);
        return Physics2D.Raycast(from, Vector2.down, 0.35f, groundMask).collider != null;
    }

    private void FixedUpdate()
    {
        if (dead || body == null || busy)
            return;

        if (kind == Kind.Lantern)
            LanternMove();
        else
            GroundMove();
    }

    // ---------- ground enemies (knight, mimic) ----------

    private void GroundMove()
    {
        if (player == null)
            return;

        Vector2 toPlayer = PlayerCenter() - (Vector2)transform.position;
        float distance = toPlayer.magnitude;

        if (!aware && distance <= detectionRange)
        {
            aware = true;

            if (kind == Kind.Mimic && !awake)
            {
                StartCoroutine(WakeUp());
                return;
            }
        }
        else if (aware && distance > detectionRange * 1.8f)
            aware = false;

        if (kind == Kind.Mimic && !awake)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            return;
        }

        float vx = 0f;

        if (aware && Mathf.Abs(toPlayer.x) > attackRange * 0.8f && Mathf.Abs(toPlayer.y) < 7f && GroundAhead(1.1f))
            vx = Mathf.Sign(toPlayer.x) * moveSpeed * (Mathf.Abs(toPlayer.x) > 7f ? 1.9f : 1f);

        body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, vx, 30f * Time.fixedDeltaTime), body.linearVelocity.y);

        bool moving = Mathf.Abs(body.linearVelocity.x) > 0.4f;
        bool run = moving && Mathf.Abs(toPlayer.x) > 7f;

        if (moving != movingAnim || (moving && run != runAnim))
        {
            movingAnim = moving;
            runAnim = run;
            PlayState(P + (moving ? (run ? "Run" : "Walk") : "Idle"));

            if (run && (kind == Kind.Knight || kind == Kind.Jaguar))
                Show("Run Trail", fxTrail, transform.position + new Vector3(-facing * 1.8f, 1.2f, 0f), new Vector2(facing * 2.6f, 1.6f), 0.4f, 4);
        }

        if (aware && cooldown <= 0f && Mathf.Abs(toPlayer.y) < 4f)
            ChooseGroundAttack(Mathf.Abs(toPlayer.x));
    }

    // ---------- the lantern floats ----------

    private void LanternMove()
    {
        float bob = Mathf.Sin(Time.time * 2.0f + bobPhase) * 0.25f;

        if (player == null)
        {
            body.linearVelocity = new Vector2(0f, bob);
            return;
        }

        Vector2 toPlayer = PlayerCenter() - (Vector2)transform.position;
        float distance = toPlayer.magnitude;

        if (!aware && distance <= detectionRange)
            aware = true;
        else if (aware && distance > detectionRange * 1.8f)
            aware = false;

        Vector2 desired;

        if (!aware)
        {
            Vector2 back = home - (Vector2)transform.position;
            desired = new Vector2(Mathf.Clamp(back.x, -1f, 1f) * moveSpeed * 0.5f, Mathf.Clamp(back.y, -1f, 1f) * moveSpeed * 0.5f + bob);
        }
        else
        {
            float dx = Mathf.Abs(toPlayer.x);
            float vx = 0f;

            if (dx > preferredDistance + 1.2f) vx = Mathf.Sign(toPlayer.x) * moveSpeed * (Mathf.Abs(toPlayer.x) > 7f ? 1.9f : 1f);
            else if (dx < preferredDistance - 2.2f) vx = -Mathf.Sign(toPlayer.x) * moveSpeed * 0.8f;

            float targetY = player.position.y + hoverHeight;
            float vy = Mathf.Clamp((targetY - transform.position.y) * 2f, -moveSpeed, moveSpeed) + bob;
            desired = new Vector2(vx, vy);
        }

        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, desired, 12f * Time.fixedDeltaTime);

        if (aware && cooldown <= 0f)
        {
            float roll = Random.value;

            if (distance <= 3.6f && roll < 0.6f) StartCoroutine(Teleport());
            else if (roll < 0.40f) StartCoroutine(SoulBolt());
            else if (roll < 0.72f) StartCoroutine(TripleBolt());
            else if (distance <= 12f) StartCoroutine(SoulDrain());
            else StartCoroutine(SoulBolt());
        }
    }

    private void BeginAttack(string state)
    {
        busy = true;
        movingAnim = false;
        body.linearVelocity = new Vector2(0f, kind == Kind.Lantern ? 0f : body.linearVelocity.y);
        PlayState(state);
    }

    private void EndAttack(float extraCooldown)
    {
        busy = false;
        guarding = false;
        cooldown = attackCooldown + extraCooldown;
        PlayState(P + "Idle");
    }

    private Vector2 AimFrom(Vector2 from)
    {
        Vector2 aim = PlayerCenter() - from;

        if (aim.sqrMagnitude < 0.01f)
            aim = Vector2.right * facing;

        return aim.normalized;
    }

    // hurts the warrior if he is inside the box (centre relative to this enemy, in the facing direction)
    private bool DamageBox(Vector2 offset, Vector2 size, float damage)
    {
        if (player == null)
            return false;

        Vector2 centre = (Vector2)transform.position + new Vector2(offset.x * facing, offset.y);

        foreach (Collider2D c in Physics2D.OverlapBoxAll(centre, size, 0f))
        {
            if (c == null || c.isTrigger)
                continue;

            if (c.transform == player || c.transform.IsChildOf(player))
            {
                player.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
                return true;
            }
        }

        return false;
    }

    private void Show(string name, Sprite pic, Vector3 pos, Vector2 size, float life, int order)
    {
        if (pic == null)
            return;

        Vector3 rel = pos - transform.position;
        if (Mathf.Abs(rel.x) < 12f && Mathf.Abs(rel.y) < 12f) pos = transform.position + rel * bigScale;
        IgnivarEffect e = IgnivarEffect.Create(name, new Sprite[] { pic }, pos, size * bigScale, 12f, order);
        e.lifetime = life;
    }

    // =========================================================
    // SOUL LANTERN
    // =========================================================

    private IEnumerator SoulBolt()
    {
        BeginAttack("sl_Bolt");
        yield return new WaitForSeconds(0.30f);

        if (!dead)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(facing * 1.0f, -0.1f);
            FireProjectile(fxBolt, from, AimFrom(from), 11f, boltDamage, 1.4f, 0f, 0f);
        }

        yield return new WaitForSeconds(ClipLength("sl_Bolt") - 0.30f + 0.1f);
        EndAttack(0f);
    }

    private IEnumerator TripleBolt()
    {
        BeginAttack("sl_Triple");
        yield return new WaitForSeconds(0.32f);

        if (!dead)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(facing * 1.0f, -0.1f);
            Vector2 aim = AimFrom(from);
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float[] spread = { -18f, 0f, 18f };

            for (int i = 0; i < spread.Length; i++)
            {
                float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
                FireProjectile(fxBolt, from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 9.5f, boltDamage * 0.8f, 1.2f, 0f, 0f);
            }
        }

        yield return new WaitForSeconds(ClipLength("sl_Triple") - 0.32f + 0.1f);
        EndAttack(0.2f);
    }

    private IEnumerator SoulDrain()
    {
        BeginAttack("sl_Drain");
        yield return new WaitForSeconds(0.32f);

        float length = ClipLength("sl_Drain");
        float t = 0.32f;
        IgnivarEffect beam = null;
        float tick = 0f;

        while (!dead && t < length)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(facing * 0.9f, -0.1f);
            Vector2 aim = AimFrom(from);
            float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

            if (beam == null && fxBeam != null)
            {
                beam = IgnivarEffect.Create("Soul Drain", new Sprite[] { fxBeam }, from, new Vector2(1f, 1f), 12f, 7);
                beam.lifetime = length;
            }

            if (beam != null)
            {
                float len = 8f;
                beam.transform.position = from + aim * (len * 0.5f);
                beam.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                beam.transform.localScale = new Vector3(len / (fxBeam.rect.width / 100f), 1.2f / (fxBeam.rect.height / 100f), 1f);
            }

            tick += Time.deltaTime;

            if (tick >= 0.2f)
            {
                tick = 0f;
                RaycastHit2D[] hits = Physics2D.RaycastAll(from, aim, 8f);

                foreach (RaycastHit2D h in hits)
                {
                    if (h.collider == null || h.collider.isTrigger)
                        continue;

                    if (h.collider.CompareTag("Ground"))
                        break;

                    if (player != null && (h.collider.transform == player || h.collider.transform.IsChildOf(player)))
                    {
                        player.SendMessageUpwards("TakeDamage", drainDamage, SendMessageOptions.DontRequireReceiver);
                        break;
                    }
                }
            }

            t += Time.deltaTime;
            yield return null;
        }

        if (beam != null)
            Destroy(beam.gameObject);

        EndAttack(0.4f);
    }

    private IEnumerator Teleport()
    {
        BeginAttack("sl_TeleOut");
        yield return new WaitForSeconds(ClipLength("sl_TeleOut"));

        if (dead)
            yield break;

        // reappear on the other side of the warrior, up in the air
        Vector2 pc = PlayerCenter();
        float side = transform.position.x < pc.x ? 1f : -1f;
        Vector2 target = new Vector2(pc.x + side * Random.Range(5f, 8f), pc.y + hoverHeight + Random.Range(0f, 1.5f));

        if (Physics2D.OverlapCircle(target, 0.8f, groundMask) != null)
            target.y += 3f;

        transform.position = target;
        PlayState("sl_TeleIn");
        yield return new WaitForSeconds(ClipLength("sl_TeleIn"));

        EndAttack(-0.6f);
    }

    // =========================================================
    // PROJECTILES
    // =========================================================

    private void FireProjectile(Sprite pic, Vector2 from, Vector2 dir, float speed, float damage, float scale, float spriteAngle, float unused)
    {
        if (pic == null)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Grave Projectile", new Sprite[] { pic }, from, new Vector2(scale, scale), 12f, 7);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        e.transform.rotation = Quaternion.Euler(0f, 0f, angle - spriteAngle);
        e.velocity = dir * speed;
        e.lifetime = 2.4f;
        e.damage = damage;
        e.hitSize = new Vector2(0.9f * scale, 0.9f * scale);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = true;
        e.groundMask = groundMask;

        if (fxBoltImpact != null && kind == Kind.Lantern)
        {
            e.impactFrames = new Sprite[] { fxBoltImpact };
            e.impactFps = 12f;
            e.impactScale = 1.0f;
        }
    }

    // =========================================================
    // HEALTH
    // =========================================================

    public void TakeDamage(float damage)
    {
        if (dead || damage <= 0f)
            return;

        if (guarding)
            { damage *= guardTakes; Show("Guard Block", fxGuard, transform.position + new Vector3(facing * 1.2f, 1.7f, 0f), new Vector2(facing * 2.8f, 2.8f), 0.25f, 8); }

        // a sleeping mimic wakes up when struck
        aware = true;

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (kind == Kind.Mimic && !awake && !busy)
        {
            StartCoroutine(WakeUp());
            return;
        }

        // a short flinch while it is not fighting; it never interrupts an attack
        if (!busy && hurtTimer <= 0f && !EnemyCombat.StaggerWhenHit)
        {
            hurtTimer = 2.5f;
            StartCoroutine(HurtRoutine());
        }
    }

    public void TakeDamage(int damage)
    {
        TakeDamage((float)damage);
    }

    private IEnumerator HurtRoutine()
    {
        busy = true;
        movingAnim = false;

        if (kind != Kind.Lantern)
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        else
            body.linearVelocity = Vector2.zero;

        PlayState(P + "Hurt");

        if (kind == Kind.Mimic || kind == Kind.Jaguar || kind == Kind.Guardian || kind == Kind.Crawler || kind == Kind.Turtle || kind == Kind.Serpent)
            Show("Hit Spark", fxHitSpark, transform.position + new Vector3(0f, 1.4f, 0f), new Vector2(1.8f, 1.8f), 0.25f, 8);

        yield return new WaitForSeconds(ClipLength(P + "Hurt") + 0.05f);

        if (!dead)
        {
            busy = false;
            PlayState(P + "Idle");
        }
    }

    private void Die()
    {
        if (dead)
            return;

        dead = true;
        StopAllCoroutines();
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        if (body != null)
            body.linearVelocity = Vector2.zero;

        SetHidden(false);
        PlayState(P + "Death");

        if (kind == Kind.Mimic)
            StartCoroutine(MimicDeathFx());

        if (kind == Kind.Knight)
            Show("Knight Boom", fxDeathBoom, transform.position + new Vector3(0f, 1.4f, 0f), new Vector2(5.2f, 4.6f), 0.6f, 8);

        if (kind == Kind.Jaguar || kind == Kind.Guardian) TempleDeath();

        if (kind == Kind.Crawler) BogDeath();

        if (kind == Kind.Turtle || kind == Kind.Serpent) LavaDeath();

        EnemyCorpse.Leave(gameObject);
    }

    public float GetCurrentHealth() { return currentHealth; }
    public float GetMaxHealth() { return maxHealth; }
    public bool IsDead() { return dead; }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
