using System.Collections;
using UnityEngine;

// =============================================================
// SKY ENEMIES  (Level 7)
//
// One script for the two flyers of the sky kingdom:
//
//   SKY SENTINEL  a hovering crystal guardian
//       Energy Bolt    one fast bolt of blue energy
//       Sky Beam       a ring marks the ground, then a beam falls from the sky
//       Orb Barrage    a fan of glowing orbs
//       Barrier Pulse  when you are close, a shock ring bursts around it
//
//   STORM HARPY   a fast winged huntress
//       Wind Slash     a crescent of wind flies at you
//       Thunder Feather a fan of lightning feathers
//       Lightning Dive she swoops down at you, lightning strikes where she lands
//       Wind Retreat   when you are close she bursts away
//
// Like the other enemies, being hit never stops an attack. The size of
// the picture is the same in every animation (the animation clips set it).
//
// Attack timings match the animation clips (see SkyEnemyBuilder).
// =============================================================

public class SkyEnemyAI : MonoBehaviour
{
    public enum Kind { Sentinel, Harpy, Griffin }

    [Header("Who")]
    public Kind kind = Kind.Sentinel;

    [Header("Health")]
    public float maxHealth = 80f;

    [Header("Senses & movement")]
    public float detectionRange = 20f;
    public float moveSpeed = 3.2f;
    public float preferredDistance = 7.5f;
    public float hoverHeight = 3.2f;
    public float bobAmount = 0.3f;
    public float attackCooldown = 2.4f;

    [Header("Damage")]
    public float boltDamage = 12f;
    public float beamDamage = 16f;
    public float orbDamage = 8f;
    public float pulseDamage = 14f;
    public float slashDamage = 10f;
    public float diveDamage = 12f;
    public float featherDamage = 8f;
    public float lightningDamage = 10f;

    [Header("Pictures (set by the prefab)")]
    public Animator animator;
    public SpriteRenderer sprite;
    public Sprite boltSprite;
    public Sprite impactSprite;
    public Sprite orbSprite;
    public Sprite beamSprite;
    public Sprite beamRingSprite;
    public Sprite[] pulseFrames;
    public Sprite[] slashFrames;
    public Sprite[] lightningFrames;
    public Sprite featherSprite;
    public Sprite sparkSprite;
    public Sprite[] gustFrames;

    // ---- animation timings (seconds) -------------------------
    // sentinel
    private const float BoltFire = 0.30f, BoltLength = 0.50f;
    private const float BeamStrike = 0.75f, BeamLength = 1.08f;
    private const float BarrageFire = 0.44f, BarrageLength = 0.78f;
    private const float PulseFire = 0.22f, PulseLength = 0.67f;
    // harpy
    private const float SlashFire = 0.25f, SlashLength = 0.50f;
    private const float FeatherFire = 0.20f, FeatherLength = 0.50f;
    private const float DiveWindup = 0.33f, DiveLength = 0.67f;
    private const float RetreatLength = 0.42f;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private bool aware;
    private float cooldown;
    private float hurtTimer;
    private int facing = 1;
    private float bobPhase;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Vector2 home;
    private LayerMask groundMask;

    private bool IsSentinel { get { return kind == Kind.Sentinel; } }
    private string P { get { return kind == Kind.Griffin ? "gf_" : (IsSentinel ? "sk_" : "hp_"); } }

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        currentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();
        solids = GetComponentsInChildren<Collider2D>();

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        bobPhase = Random.Range(0f, 6.28f);
        cooldown = Random.Range(0.8f, 1.5f);
        groundMask = LayerMask.GetMask("Ground");
    }

    private void Start()
    {
        home = transform.position;
        PlayState(IsSentinel ? "sk_Idle" : "hp_Idle");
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

    private float PlayerFeetY()
    {
        if (player == null)
            return transform.position.y;

        float y = player.position.y;

        foreach (Collider2D c in player.GetComponentsInChildren<Collider2D>())
        {
            if (c != null && !c.isTrigger)
                y = Mathf.Min(y, c.bounds.min.y);
        }

        return y;
    }

private void PlayState(string state)
    {
        // the griffin reuses the harpy's state names: hp_Idle -> gf_Idle, hp_Fly -> gf_Fly
        if (kind == Kind.Griffin && state.StartsWith("hp_"))
            state = "gf_" + state.Substring(3);

        if (animator != null)
            animator.Play(state, 0, 0f);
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

        if (player != null && !busy)
        {
            float dx = player.position.x - transform.position.x;

            if (Mathf.Abs(dx) > 0.3f)
                facing = dx > 0f ? 1 : -1;
        }

        if (sprite != null)
            sprite.flipX = facing < 0;
    }

    private bool movingAnim;

    private void FixedUpdate()
    {
        if (dead || body == null || busy)
            return;

        float bob = Mathf.Sin(Time.time * 2.2f + bobPhase) * bobAmount;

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
            // wait where it was placed, bobbing in the air
            Vector2 back = home - (Vector2)transform.position;
            desired = new Vector2(Mathf.Clamp(back.x, -1f, 1f) * moveSpeed * 0.5f, Mathf.Clamp(back.y, -1f, 1f) * moveSpeed * 0.5f + bob);
        }
        else
        {
            float dx = Mathf.Abs(toPlayer.x);
            float vx = 0f;

            if (dx > preferredDistance + 1.2f)
                vx = Mathf.Sign(toPlayer.x) * moveSpeed;
            else if (dx < preferredDistance - 2.2f)
                vx = -Mathf.Sign(toPlayer.x) * moveSpeed * 0.8f;

            float targetY = player.position.y + hoverHeight;
            float vy = Mathf.Clamp((targetY - transform.position.y) * 2.2f, -moveSpeed, moveSpeed) + bob;
            desired = new Vector2(vx, vy);
        }

        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, desired, 14f * Time.fixedDeltaTime);

        bool moving = body.linearVelocity.magnitude > 0.8f;

        if (moving != movingAnim)
        {
            movingAnim = moving;
            PlayState(IsSentinel ? (moving ? "sk_Float" : "sk_Idle") : (moving ? "hp_Fly" : "hp_Idle"));
        }

        if (aware && cooldown <= 0f)
            ChooseAttack(distance);
    }

    // =========================================================
    // CHOOSING AN ATTACK
    // =========================================================

private void ChooseAttack(float distance)
    {
        float roll = Random.value;

        if (kind == Kind.Griffin)
        {
            if (distance <= 4.8f)
                StartCoroutine(roll < 0.6f ? ClawSwipe() : WingGust());
            else if (distance <= detectionRange)
                StartCoroutine(roll < 0.4f ? WingGust() : SkyPounce());
            return;
        }

        if (IsSentinel)
        {
            if (distance <= 6.5f)
                StartCoroutine(roll < 0.65f ? BarrierPulse() : EnergyBolt());
            else if (distance <= detectionRange)
            {
                if (roll < 0.40f) StartCoroutine(EnergyBolt());
                else if (roll < 0.70f) StartCoroutine(OrbBarrage());
                else StartCoroutine(SkyBeam());
            }
        }
        else
        {
            if (distance <= 4.6f)
                StartCoroutine(roll < 0.5f ? WindRetreat() : WindSlash());
            else if (distance <= detectionRange)
            {
                if (roll < 0.35f) StartCoroutine(WindSlash());
                else if (roll < 0.65f) StartCoroutine(ThunderFeather());
                else StartCoroutine(LightningDive());
            }
        }
    }

    private void BeginAttack(string state)
    {
        busy = true;
        movingAnim = false;
        body.linearVelocity = Vector2.zero;
        PlayState(state);
    }

    private void EndAttack(float extraCooldown)
    {
        busy = false;
        cooldown = attackCooldown + extraCooldown;
        PlayState(IsSentinel ? "sk_Idle" : "hp_Idle");
    }

    private Vector2 AimFrom(Vector2 from)
    {
        Vector2 aim = PlayerCenter() - from;

        if (aim.sqrMagnitude < 0.01f)
            aim = Vector2.right * facing;

        return aim.normalized;
    }

    // =========================================================
    // SKY SENTINEL ATTACKS
    // =========================================================

    private IEnumerator EnergyBolt()
    {
        BeginAttack("sk_Bolt");
        yield return new WaitForSeconds(BoltFire);

        if (!dead)
        {
            Vector2 hand = (Vector2)transform.position + new Vector2(facing * 1.8f, 0.15f);
            Vector2 dir = AimFrom(hand);
            FireProjectile(boltSprite, hand, dir, 12f, boltDamage, 1.15f, true, 180f);
        }

        yield return new WaitForSeconds(BoltLength - BoltFire + 0.15f);
        EndAttack(0f);
    }

    private IEnumerator SkyBeam()
    {
        BeginAttack("sk_Beam");

        // the beam falls where the warrior stands right now
        float x = player != null ? player.position.x : transform.position.x;
        Vector3 target = new Vector3(x, PlayerFeetY(), 0f);

        IgnivarEffect.CreateWarningRing(target + Vector3.up * 0.05f, 2.6f, BeamStrike);

        yield return new WaitForSeconds(BeamStrike);

        if (!dead && beamSprite != null)
        {
            IgnivarEffect beam = IgnivarEffect.Create("Sky Beam", new Sprite[] { beamSprite }, target, new Vector2(2.3f, 8.5f), 12f, 9);
            beam.lifetime = 0.55f;
            beam.damage = beamDamage;
            beam.hitSize = new Vector2(1.5f, 12f);
            beam.hitOffset = new Vector2(0f, 6.2f);

            if (beamRingSprite != null)
            {
                IgnivarEffect ring = IgnivarEffect.Create("Sky Beam Ring", new Sprite[] { beamRingSprite }, target + Vector3.up * 0.4f, new Vector2(2.6f, 2.6f), 12f, 8);
                ring.lifetime = 0.55f;
            }
        }

        yield return new WaitForSeconds(BeamLength - BeamStrike + 0.15f);
        EndAttack(0.4f);
    }

    private IEnumerator OrbBarrage()
    {
        BeginAttack("sk_Barrage");
        yield return new WaitForSeconds(BarrageFire);

        if (!dead)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.4f);
            Vector2 aim = AimFrom(from);
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float[] spread = { -26f, -13f, 0f, 13f, 26f };

            for (int i = 0; i < spread.Length; i++)
            {
                float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                FireProjectile(orbSprite, from + d * 1.6f, d, 7.5f, orbDamage, 1.7f, false, 0f);
            }
        }

        yield return new WaitForSeconds(BarrageLength - BarrageFire + 0.15f);
        EndAttack(0.3f);
    }

    private IEnumerator BarrierPulse()
    {
        BeginAttack("sk_Barrier");
        yield return new WaitForSeconds(PulseFire);

        const float radius = 6.2f;

        if (!dead && pulseFrames != null && pulseFrames.Length > 0)
        {
            IgnivarEffect pulse = IgnivarEffect.Create("Barrier Pulse", pulseFrames, transform.position, new Vector2(7.2f, 7.2f), 12f, 4);
            pulse.lifetime = 0f;
        }

        yield return new WaitForSeconds(0.2f);

        if (!dead && player != null)
        {
            float d = Vector2.Distance(transform.position, PlayerCenter());

            if (d <= radius)
                player.SendMessageUpwards("TakeDamage", pulseDamage, SendMessageOptions.DontRequireReceiver);
        }

        yield return new WaitForSeconds(PulseLength - PulseFire - 0.2f + 0.15f);
        EndAttack(0.3f);
    }

    // =========================================================
    // STORM HARPY ATTACKS
    // =========================================================

    private IEnumerator WindSlash()
    {
        BeginAttack("hp_Slash");
        yield return new WaitForSeconds(SlashFire);

        if (!dead && slashFrames != null && slashFrames.Length > 0)
        {
            Vector3 pos = transform.position + new Vector3(facing * 2.0f, 0.15f, 0f);
            Vector2 dir = AimFrom(pos);
            dir.x = Mathf.Abs(dir.x) < 0.5f ? 0.5f * facing : dir.x;
            dir = dir.normalized;

            IgnivarEffect e = IgnivarEffect.Create("Wind Slash", slashFrames, pos, new Vector2(facing * 2.8f, 2.8f), 14f, 7);
            e.velocity = dir * 11f;
            e.lifetime = 0.6f;
            e.damage = slashDamage;
            e.hitSize = new Vector2(2.6f, 3.8f);
            e.hitOffset = new Vector2(0.4f, 0f);
            e.damageFromFrame = 1;
        }

        yield return new WaitForSeconds(SlashLength - SlashFire + 0.1f);
        EndAttack(0f);
    }

    private IEnumerator ThunderFeather()
    {
        BeginAttack("hp_Thunder");
        yield return new WaitForSeconds(FeatherFire);

        if (!dead)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(facing * 1.4f, 0.3f);
            Vector2 aim = AimFrom(from);
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float[] spread = { -16f, 0f, 16f };

            for (int i = 0; i < spread.Length; i++)
            {
                float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                FireProjectile(featherSprite, from, d, 10.5f, featherDamage, 1.5f, false, -60f);
            }
        }

        yield return new WaitForSeconds(FeatherLength - FeatherFire + 0.15f);
        EndAttack(0f);
    }

    private IEnumerator LightningDive()
    {
        BeginAttack("hp_Dive");
        yield return new WaitForSeconds(DiveWindup);

        if (dead)
            yield break;

        // swoop at where the warrior is now
        Vector2 start = transform.position;
        Vector2 target = PlayerCenter();
        Vector2 dir = (target - start).normalized;

        if (Mathf.Abs(dir.x) > 0.1f)
            facing = dir.x > 0f ? 1 : -1;

        EnemyBodyBoundary.PassThroughPlayer(gameObject, true);

        float t = 0f;
        float diveTime = Mathf.Clamp(Vector2.Distance(start, target) / 19f, 0.18f, 0.40f);
        bool hit = false;

        while (t < diveTime && !dead)
        {
            body.linearVelocity = dir * 19f;

            if (!hit && player != null && Vector2.Distance(transform.position, PlayerCenter()) < 2.1f)
            {
                hit = true;
                player.SendMessageUpwards("TakeDamage", diveDamage, SendMessageOptions.DontRequireReceiver);
            }

            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = Vector2.zero;
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        if (dead)
            yield break;

        // lightning strikes where she pulled up
        if (lightningFrames != null && lightningFrames.Length > 0)
        {
            Vector3 pos = transform.position;
            IgnivarEffect e = IgnivarEffect.Create("Dive Lightning", lightningFrames, pos + Vector3.down * 1.4f, new Vector2(2.6f, 2.6f), 14f, 8);
            e.lifetime = 0f;
            e.damage = lightningDamage;
            e.hitSize = new Vector2(2.6f, 5.0f);
            e.hitOffset = new Vector2(0f, 2.5f);
            e.damageFromFrame = 1;
        }

        float rest = DiveLength - DiveWindup - diveTime;

        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        yield return new WaitForSeconds(0.25f);
        EndAttack(0.5f);
    }

    private IEnumerator WindRetreat()
    {
        BeginAttack("hp_Retreat");

        Vector2 away = new Vector2(-facing, 0.35f).normalized;

        if (gustFrames != null && gustFrames.Length > 0)
        {
            IgnivarEffect g = IgnivarEffect.Create("Wind Gust", gustFrames, transform.position, new Vector2(facing * -2.0f, 2.0f), 16f, 5);
            g.lifetime = 0f;
        }

        float t = 0f;

        while (t < 0.36f && !dead)
        {
            body.linearVelocity = away * 11f;
            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(Mathf.Max(0f, RetreatLength - 0.36f) + 0.1f);
        EndAttack(-0.8f);
    }

// =========================================================
    // CLOUD GRIFFIN ATTACKS
    // =========================================================

    private IEnumerator ClawSwipe()
    {
        BeginAttack("gf_Claw");
        yield return new WaitForSeconds(0.17f);

        if (!dead && slashFrames != null && slashFrames.Length > 0)
        {
            Vector3 pos = transform.position + new Vector3(facing * 2.4f, 0.2f, 0f);
            IgnivarEffect e = IgnivarEffect.Create("Claw Swipe", slashFrames, pos, new Vector2(facing * 3.4f, 3.4f), 14f, 7);
            e.velocity = new Vector2(facing * 5f, 0f);
            e.lifetime = 0.35f;
            e.damage = slashDamage;
            e.hitSize = new Vector2(3.4f, 3.8f);
            e.hitOffset = new Vector2(0f, 0f);
        }

        yield return new WaitForSeconds(0.17f + 0.12f);
        EndAttack(0f);
    }

    private IEnumerator WingGust()
    {
        BeginAttack("gf_Gust");
        yield return new WaitForSeconds(0.22f);

        if (!dead && gustFrames != null && gustFrames.Length > 0)
        {
            Vector3 pos = transform.position + new Vector3(facing * 2.6f, 0.1f, 0f);
            Vector2 dir = AimFrom(pos);
            dir.x = Mathf.Abs(dir.x) < 0.6f ? 0.6f * facing : dir.x;
            dir = dir.normalized;

            IgnivarEffect e = IgnivarEffect.Create("Wing Gust", gustFrames, pos, new Vector2(facing * 5.2f, 2.4f), 12f, 7);
            e.velocity = dir * 9f;
            e.lifetime = 1.2f;
            e.damage = boltDamage;
            e.hitSize = new Vector2(4.4f, 2.2f);
        }

        yield return new WaitForSeconds(0.55f - 0.22f + 0.15f);
        EndAttack(0.2f);
    }

    private IEnumerator SkyPounce()
    {
        BeginAttack("gf_Pounce");
        yield return new WaitForSeconds(0.2f);

        if (dead)
            yield break;

        Vector2 start = transform.position;
        Vector2 target = PlayerCenter();
        Vector2 dir = (target - start).normalized;

        if (Mathf.Abs(dir.x) > 0.1f)
            facing = dir.x > 0f ? 1 : -1;

        EnemyBodyBoundary.PassThroughPlayer(gameObject, true);

        float t = 0f;
        float diveTime = Mathf.Clamp(Vector2.Distance(start, target) / 20f, 0.16f, 0.34f);
        bool hit = false;

        while (t < diveTime && !dead)
        {
            body.linearVelocity = dir * 20f;

            if (!hit && player != null && Vector2.Distance(transform.position, PlayerCenter()) < 2.4f)
            {
                hit = true;
                player.SendMessageUpwards("TakeDamage", diveDamage, SendMessageOptions.DontRequireReceiver);
            }

            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = Vector2.zero;
        EnemyBodyBoundary.PassThroughPlayer(gameObject, false);

        if (dead)
            yield break;

        // a burst of cloud where it lands, hurting anything close
        if (pulseFrames != null && pulseFrames.Length > 0)
        {
            IgnivarEffect e = IgnivarEffect.Create("Pounce Impact", pulseFrames, transform.position + Vector3.down * 1.0f, new Vector2(4.6f, 3.6f), 12f, 6);
            e.lifetime = 0.45f;
        }

        if (player != null && !hit && Vector2.Distance(transform.position, PlayerCenter()) < 3.2f)
            player.SendMessageUpwards("TakeDamage", pulseDamage, SendMessageOptions.DontRequireReceiver);

        PlayState("gf_Land");
        yield return new WaitForSeconds(0.45f);
        EndAttack(0.4f);
    }


    // =========================================================
    // PROJECTILES
    // =========================================================

    // spriteAngle: the direction the picture points when its rotation is 0 (degrees)
    private void FireProjectile(Sprite pic, Vector2 from, Vector2 dir, float speed, float damage, float scale, bool bolt, float spriteAngle)
    {
        if (pic == null)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Sky Projectile", new Sprite[] { pic }, from, new Vector2(scale, scale), 12f, 7);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        e.transform.rotation = Quaternion.Euler(0f, 0f, angle - spriteAngle);
        e.velocity = dir * speed;
        e.lifetime = 2.4f;
        e.damage = damage;
        e.hitSize = new Vector2(0.9f * scale, 0.9f * scale);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = true;
        e.groundMask = groundMask;

        if (impactSprite != null)
        {
            e.impactFrames = new Sprite[] { impactSprite, sparkSprite != null ? sparkSprite : impactSprite };
            e.impactFps = 14f;
            e.impactScale = bolt ? 1.1f : 0.8f;
        }
    }

    // =========================================================
    // HEALTH
    // =========================================================

    public void TakeDamage(float damage)
    {
        if (dead || damage <= 0f)
            return;

        aware = true;
        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        // a short flinch while it is not fighting; it never interrupts an attack
        if (!busy && hurtTimer <= 0f && !EnemyCombat.StaggerWhenHit)
        {
            hurtTimer = 3f;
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
        body.linearVelocity = Vector2.zero;
        PlayState(P + "Hurt");

        yield return new WaitForSeconds(0.34f);

        if (!dead)
        {
            busy = false;
            PlayState(IsSentinel ? "sk_Idle" : "hp_Idle");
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

        PlayState(P + "Death");
        EnemyCorpse.Leave(gameObject);          // the body falls and stays where it lands
        StartCoroutine(FadeAway());
    }

    private IEnumerator FadeAway()
    {
        yield return new WaitForSeconds(4f);

        float t = 0f;
        const float fade = 1.5f;

        while (t < fade)
        {
            t += Time.deltaTime;

            if (sprite != null)
            {
                Color c = sprite.color;
                c.a = 1f - Mathf.Clamp01(t / fade);
                sprite.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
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
