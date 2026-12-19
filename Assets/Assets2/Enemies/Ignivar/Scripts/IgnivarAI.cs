using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =============================================================
// IGNIVAR - the Molten King (boss of Level 8)
//
// Sleeps until the warrior walks into the arena, then fights in
// three phases (by how much health is left):
//
//   Phase 1  (100% - 66%)  Flame Slash, Fireball, Lava Eruption
//   Phase 2  ( 66% - 33%)  + Meteor Strike
//   Phase 3  ( 33% -  0%)  + Inferno Combo, faster and angrier
//
// Every attack plays its own animation and the damage, fire and
// projectiles appear on the exact frame the animation shows them.
// =============================================================

public class IgnivarAI : MonoBehaviour
{
    private enum BossState { Dormant, Idle, Attacking, Hurt, Dead }
    private enum AttackType { FlameSlash, Fireball, LavaEruption, MeteorStrike, InfernoCombo }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer sprite;

    [Header("Arena")]
    [Tooltip("Ignivar never walks outside these two x positions.")]
    public float arenaMinX = -1000f;
    public float arenaMaxX = 1000f;
    [Tooltip("He wakes up when the warrior is this close (sideways).")]
    public float wakeRange = 24f;
    [Tooltip("The fight only starts once the warrior is past this x (the arena door).")]
    public float wakeMinX = -1000f;
    public string playerTag = "Player";

    [Header("Health")]
    [SerializeField] private float maxHealth = 1200f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.4f;
    [SerializeField] private float stopDistance = 3.4f;

    [Header("Damage")]
    [SerializeField] private float flameSlashDamage = 16f;
    [SerializeField] private float fireballDamage = 14f;
    [SerializeField] private float eruptionDamage = 18f;
    [SerializeField] private float meteorDamage = 22f;
    [SerializeField] private float comboFireballDamage = 10f;
    [SerializeField] private float comboSlashDamage = 18f;

    [Header("Cooldowns (seconds)")]
    [SerializeField] private float flameSlashCooldown = 2.5f;
    [SerializeField] private float fireballCooldown = 4f;
    [SerializeField] private float eruptionCooldown = 7f;
    [SerializeField] private float meteorCooldown = 11f;
    [SerializeField] private float comboCooldown = 12f;
    [SerializeField] private float attackRecovery = 0.7f;

    [Header("Effect Frames (filled by the builder)")]
    public Sprite[] slashFrames;
    public Sprite[] comboSlashFrames;
    public Sprite[] eruptionFrames;
    public Sprite[] meteorFallFrames;
    public Sprite[] meteorHitFrames;
    public Sprite[] fireballFrames;
    public Sprite[] dustFrames;

    [Header("Effect Facing (tick if the artwork points the other way)")]
    public bool slashPointsLeft = true;
    public bool fireballPointsLeft = false;

    [Header("Ground")]
    public LayerMask groundMask = 1 << 7;

    // ---- animation frame timings (frame index / clip fps) ----
    private const float SlashFps = 14f;
    private const float FireballFps = 12f;
    private const float EruptionFps = 14f;
    private const float MeteorFps = 12f;
    private const float ComboFps = 12f;

    private const float SlashLength = 12f / SlashFps;
    private const float FireballLength = 13f / FireballFps;
    private const float EruptionLength = 25f / EruptionFps;
    private const float MeteorLength = 25f / MeteorFps;
    private const float ComboLength = 25f / ComboFps;

    private BossState state = BossState.Dormant;
    private Transform player;
    private float currentHealth;
    private float facing = 1f;
    private float desiredVx;
    private float recoverTimer;
    private float hurtTimer;
    private float decisionTimer;
    private bool phaseStaggerPending;
    private int lastPhase = 1;
    private AttackType lastAttack = AttackType.MeteorStrike;
    private readonly Dictionary<AttackType, float> cooldowns = new Dictionary<AttackType, float>();
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    // ============================================================
    // SETUP
    // ============================================================

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        foreach (AttackType a in System.Enum.GetValues(typeof(AttackType)))
            cooldowns[a] = 0f;

        currentHealth = maxHealth;
    }

    private void Start()
    {
        FindPlayer();
        PlayState("Ignivar_Idle");
    }

    private void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag(playerTag);

        if (p != null)
            player = p.transform;
    }

    // ============================================================
    // UPDATE
    // ============================================================

    private void Update()
    {
        if (state == BossState.Dead)
            return;

        if (player == null)
        {
            FindPlayer();
            return;
        }

        float dt = Time.deltaTime;

        List<AttackType> keys = new List<AttackType>(cooldowns.Keys);
        foreach (AttackType k in keys)
            if (cooldowns[k] > 0f) cooldowns[k] -= dt;

        if (recoverTimer > 0f) recoverTimer -= dt;
        if (hurtTimer > 0f) hurtTimer -= dt;

        if (state == BossState.Dormant)
        {
            TryWake();
            return;
        }

        if (state != BossState.Idle)
            return;

        FacePlayer();

        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);

        // a phase change makes him roar with pain first
        if (phaseStaggerPending)
        {
            phaseStaggerPending = false;
            StartCoroutine(HurtRoutine());
            return;
        }

        if (recoverTimer > 0f)
        {
            SetWalking(false);
            return;
        }

        decisionTimer -= dt;

        if (decisionTimer <= 0f)
        {
            decisionTimer = 0.2f;

            AttackType? pick = ChooseAttack(dist);

            if (pick.HasValue)
            {
                StartCoroutine(AttackRoutine(pick.Value));
                return;
            }
        }

        if (dist > stopDistance)
            SetWalking(true, Mathf.Sign(dx));
        else
            SetWalking(false);
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        if (state == BossState.Dead)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float vx = desiredVx;
        float x = transform.position.x;

        // never leave the arena
        if (x <= arenaMinX && vx < 0f) vx = 0f;
        if (x >= arenaMaxX && vx > 0f) vx = 0f;

        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    // ============================================================
    // WAKE UP
    // ============================================================

    private void TryWake()
    {
        float dx = Mathf.Abs(player.position.x - transform.position.x);

        if (dx > wakeRange || player.position.x < wakeMinX)
            return;

        state = BossState.Idle;
        recoverTimer = 0.8f;
    }

    // ============================================================
    // MOVEMENT HELPERS
    // ============================================================

    private void SetWalking(bool walking, float direction = 0f)
    {
        desiredVx = walking ? direction * moveSpeed * (GetPhase() >= 3 ? 1.25f : 1f) : 0f;

        if (animator != null)
            animator.SetBool(IsMovingHash, walking);
    }

    private void FacePlayer()
    {
        if (player == null)
            return;

        float dx = player.position.x - transform.position.x;

        if (Mathf.Abs(dx) < 0.1f)
            return;

        facing = dx > 0f ? 1f : -1f;

        if (sprite != null)
            sprite.flipX = facing < 0f;
    }

    private void PlayState(string stateName)
    {
        if (animator != null)
            animator.Play(stateName, 0, 0f);
    }

    // ============================================================
    // PHASES
    // ============================================================

    private int GetPhase()
    {
        float f = currentHealth / maxHealth;

        if (f > 0.66f) return 1;
        if (f > 0.33f) return 2;
        return 3;
    }

    private float CooldownScale()
    {
        int p = GetPhase();
        return p == 1 ? 1f : (p == 2 ? 0.8f : 0.6f);
    }

    // ============================================================
    // CHOOSING AN ATTACK
    // ============================================================

    private AttackType? ChooseAttack(float dist)
    {
        int phase = GetPhase();
        List<AttackType> options = new List<AttackType>();

        if (cooldowns[AttackType.FlameSlash] <= 0f && dist <= 5f)
            options.Add(AttackType.FlameSlash);

        if (cooldowns[AttackType.Fireball] <= 0f && dist >= 5f && dist <= 22f)
            options.Add(AttackType.Fireball);

        if (cooldowns[AttackType.LavaEruption] <= 0f && dist >= 2f && dist <= 20f)
            options.Add(AttackType.LavaEruption);

        if (phase >= 2 && cooldowns[AttackType.MeteorStrike] <= 0f && dist >= 3f)
            options.Add(AttackType.MeteorStrike);

        if (phase >= 3 && cooldowns[AttackType.InfernoCombo] <= 0f && dist <= 14f)
            options.Add(AttackType.InfernoCombo);

        if (options.Count == 0)
            return null;

        // do not repeat the attack he just used if there is something else
        if (options.Count > 1)
            options.Remove(lastAttack);

        // the rare, big attacks come first when they are ready
        if (options.Contains(AttackType.InfernoCombo)) return AttackType.InfernoCombo;
        if (options.Contains(AttackType.MeteorStrike) && Random.value < 0.6f) return AttackType.MeteorStrike;

        return options[Random.Range(0, options.Count)];
    }

    // ============================================================
    // ATTACK FLOW
    // ============================================================

    private IEnumerator AttackRoutine(AttackType type)
    {
        state = BossState.Attacking;
        SetWalking(false);
        FacePlayer();
        lastAttack = type;

        switch (type)
        {
            case AttackType.FlameSlash: yield return FlameSlashRoutine(); cooldowns[type] = flameSlashCooldown * CooldownScale(); break;
            case AttackType.Fireball: yield return FireballRoutine(); cooldowns[type] = fireballCooldown * CooldownScale(); break;
            case AttackType.LavaEruption: yield return LavaEruptionRoutine(); cooldowns[type] = eruptionCooldown * CooldownScale(); break;
            case AttackType.MeteorStrike: yield return MeteorStrikeRoutine(); cooldowns[type] = meteorCooldown * CooldownScale(); break;
            case AttackType.InfernoCombo: yield return InfernoComboRoutine(); cooldowns[type] = comboCooldown * CooldownScale(); break;
        }

        desiredVx = 0f;
        recoverTimer = attackRecovery * CooldownScale();

        if (state != BossState.Dead)
        {
            state = BossState.Idle;
            PlayState("Ignivar_Idle");
        }
    }

    private IEnumerator WaitUntil(float startTime, float secondsAfterStart)
    {
        while (Time.time - startTime < secondsAfterStart)
            yield return null;
    }

    // ---------------------------------------------------------
    // FLAME SLASH  (a close sweep of the sword)
    // sword is raised on frames 2-5, swings on frames 6-8
    // ---------------------------------------------------------

    private IEnumerator FlameSlashRoutine()
    {
        float start = Time.time;
        PlayState("Ignivar_FlameSlash");

        yield return WaitUntil(start, 5f / SlashFps);
        desiredVx = facing * 5f;                       // a short lunge into the swing

        yield return WaitUntil(start, 6f / SlashFps);
        SpawnSlashEffect(slashFrames, new Vector2(2.9f, 3.0f), 3.1f, 18f, slashPointsLeft);

        float end = start + 9f / SlashFps;
        bool hit = false;

        while (Time.time < end)
        {
            if (!hit)
                hit = DamagePlayerInBox(FrontPoint(3.1f, 2.7f), new Vector2(6.2f, 5.0f), flameSlashDamage);

            yield return null;
        }

        desiredVx = 0f;
        yield return WaitUntil(start, SlashLength);
    }

    // ---------------------------------------------------------
    // FIREBALL  (the ball leaves his hand on frame 7)
    // ---------------------------------------------------------

    private IEnumerator FireballRoutine()
    {
        float start = Time.time;
        PlayState("Ignivar_Fireball");

        yield return WaitUntil(start, 7f / FireballFps);

        int count = GetPhase() >= 3 ? 3 : 1;
        Vector3 hand = transform.position + new Vector3(facing * 3.0f, 3.1f, 0f);

        for (int i = 0; i < count; i++)
        {
            float spread = count == 1 ? 0f : (i - 1) * 11f;
            LaunchFireball(hand, spread, fireballDamage, 13f);
        }

        yield return WaitUntil(start, FireballLength);
    }

    // ---------------------------------------------------------
    // LAVA ERUPTION  (the sword hits the ground on frame 9)
    // geysers burst along the floor towards the warrior
    // ---------------------------------------------------------

    private IEnumerator LavaEruptionRoutine()
    {
        float start = Time.time;
        PlayState("Ignivar_LavaEruption");

        yield return WaitUntil(start, 9f / EruptionFps);

        // dust where the sword struck
        Vector3 impact = new Vector3(transform.position.x + facing * 3.1f, GroundY(transform.position.x + facing * 3.1f), 0f);
        SpawnDust(impact, 2.2f);

        int geysers = GetPhase() >= 3 ? 7 : 5;

        for (int i = 0; i < geysers; i++)
        {
            float x = transform.position.x + facing * (3.9f + 2.6f * i);
            StartCoroutine(GeyserAfter(0.12f * i, x, 0.12f));
        }

        // one geyser right under the warrior's feet (after a clear warning)
        if (GetPhase() >= 2 && player != null)
            StartCoroutine(GeyserAfter(0.1f, player.position.x, 0.55f));

        yield return WaitUntil(start, EruptionLength);
    }

    private IEnumerator GeyserAfter(float delay, float x, float warning)
    {
        yield return new WaitForSeconds(delay);

        x = Mathf.Clamp(x, arenaMinX - 1f, arenaMaxX + 1f);
        SpawnGeyser(x, warning);
    }

    private void SpawnGeyser(float x, float warning)
    {
        if (eruptionFrames == null || eruptionFrames.Length == 0)
            return;

        Vector3 pos = new Vector3(x, GroundY(x), 0f);

        if (warning > 0.2f)
            IgnivarEffect.CreateWarningRing(pos, 2.4f, warning);

        IgnivarEffect e = IgnivarEffect.Create("Ignivar Geyser", eruptionFrames, pos, new Vector2(2.4f, 2.4f), 9f, 6);
        e.firstFrameHold = warning;
        e.damage = eruptionDamage;
        e.hitSize = new Vector2(1.7f, 3.4f);
        e.hitOffset = new Vector2(0f, 1.7f);
        e.damageFromFrame = 2;
        e.damageToFrame = 8;
    }

    // ---------------------------------------------------------
    // METEOR STRIKE  (the sword calls the sky on frame 8)
    // ---------------------------------------------------------

    private IEnumerator MeteorStrikeRoutine()
    {
        float start = Time.time;
        PlayState("Ignivar_MeteorStrike");

        yield return WaitUntil(start, 8f / MeteorFps);

        StartCoroutine(MeteorShower());

        yield return WaitUntil(start, MeteorLength);
    }

    private IEnumerator MeteorShower()
    {
        int count = GetPhase() >= 3 ? 8 : 5;

        for (int i = 0; i < count; i++)
        {
            if (state == BossState.Dead || player == null)
                yield break;

            float px = player.position.x;
            float x = i == 0 ? px : px + Random.Range(-7f, 7f);
            x = Mathf.Clamp(x, arenaMinX, arenaMaxX);

            Vector3 target = new Vector3(x, GroundY(x), 0f);
            Vector3 from = target + new Vector3(-6.5f, 13f, 0f);

            if (meteorFallFrames != null && meteorFallFrames.Length > 0 && meteorHitFrames != null && meteorHitFrames.Length > 0)
                IgnivarMeteor.Launch(meteorFallFrames, meteorHitFrames, from, target, 1.15f, meteorDamage, new Vector2(3.2f, 3.4f), 2.6f, false);

            yield return new WaitForSeconds(0.28f);
        }
    }

    // ---------------------------------------------------------
    // INFERNO COMBO  (fireball volley on frames 10-12,
    // fire lands on frames 15-17, the big slash on frame 20)
    // ---------------------------------------------------------

    private IEnumerator InfernoComboRoutine()
    {
        float start = Time.time;
        PlayState("Ignivar_InfernoCombo");

        yield return WaitUntil(start, 10f / ComboFps);

        Vector3 hand = transform.position + new Vector3(facing * 3.6f, 4.1f, 0f);

        LaunchFireball(hand, -12f, comboFireballDamage, 12f);
        yield return new WaitForSeconds(0.09f);
        LaunchFireball(hand, 0f, comboFireballDamage, 12f);
        yield return new WaitForSeconds(0.09f);
        LaunchFireball(hand, 12f, comboFireballDamage, 12f);

        yield return WaitUntil(start, 15f / ComboFps);

        // the volley lands in front of him
        for (int i = 0; i < 2; i++)
        {
            float x = transform.position.x + facing * (5.5f + 2.5f * i);
            Vector3 pos = new Vector3(x, GroundY(x), 0f);

            IgnivarEffect e = IgnivarEffect.Create("Ignivar Combo Blast", meteorHitFrames, pos, new Vector2(1.7f, 1.7f), 12f, 7);
            e.damage = comboFireballDamage;
            e.hitSize = new Vector2(2.4f, 2.4f);
            e.hitOffset = new Vector2(0f, 1.2f);
            e.damageFromFrame = 0;
            e.damageToFrame = 1;
        }

        yield return WaitUntil(start, 20f / ComboFps);

        desiredVx = facing * 6f;
        SpawnSlashEffect(comboSlashFrames, new Vector2(3.4f, 3.2f), 4.2f, 14f, slashPointsLeft);

        float end = start + 23f / ComboFps;
        bool hit = false;

        while (Time.time < end)
        {
            if (!hit)
                hit = DamagePlayerInBox(FrontPoint(4.0f, 2.8f), new Vector2(8.4f, 5.6f), comboSlashDamage);

            yield return null;
        }

        desiredVx = 0f;
        yield return WaitUntil(start, ComboLength);
    }

    // ============================================================
    // EFFECT HELPERS
    // ============================================================

    private Vector3 FrontPoint(float forward, float up)
    {
        return transform.position + new Vector3(facing * forward, up, 0f);
    }

    private void SpawnSlashEffect(Sprite[] frames, Vector2 offset, float scale, float fps, bool artworkPointsLeft)
    {
        if (frames == null || frames.Length == 0)
            return;

        Vector3 pos = transform.position + new Vector3(facing * offset.x, offset.y, 0f);

        // the crescent is drawn bulging to the left; mirror it so it always bulges towards the warrior
        float sign = artworkPointsLeft ? -facing : facing;

        IgnivarEffect.Create("Ignivar Slash", frames, pos, new Vector2(sign * scale, scale), fps, 7);
    }

    private void SpawnDust(Vector3 pos, float scale)
    {
        if (dustFrames == null || dustFrames.Length == 0)
            return;

        IgnivarEffect.Create("Ignivar Dust", dustFrames, pos, new Vector2(scale, scale), 12f, 5);
    }

    private void LaunchFireball(Vector3 from, float spreadDegrees, float damage, float speed)
    {
        if (fireballFrames == null || fireballFrames.Length == 0)
            return;

        Vector2 aim = new Vector2(facing, 0f);

        if (player != null)
        {
            Vector2 toPlayer = ((Vector2)player.position + Vector2.up * 0.6f) - (Vector2)from;

            // only aim a little up or down, so the ball always leaves forwards
            toPlayer.x = Mathf.Max(Mathf.Abs(toPlayer.x), 2f) * facing;
            aim = toPlayer.normalized;
        }

        aim = Quaternion.Euler(0f, 0f, spreadDegrees * facing) * aim;
        aim.Normalize();

        float angle = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg * facing;
        float flip = fireballPointsLeft ? -facing : facing;

        IgnivarEffect e = IgnivarEffect.Create("Ignivar Fireball", fireballFrames, from, new Vector2(flip * 2.0f, 2.0f), 14f, 7);
        e.loop = true;
        e.lifetime = 3f;
        e.velocity = aim * speed;
        e.damage = damage;
        e.hitSize = new Vector2(1.3f, 1.0f);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = true;
        e.groundMask = groundMask;
        e.impactFrames = meteorHitFrames;
        e.impactFps = 16f;
        e.impactScale = 0.9f;
        e.transform.rotation = Quaternion.Euler(0f, 0f, angle * (fireballPointsLeft ? -1f : 1f));
    }

    // the floor height at some x (so geysers and meteors land on the ground)
    private float GroundY(float x)
    {
        Vector2 origin = new Vector2(x, transform.position.y + 4f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 16f, groundMask);

        foreach (RaycastHit2D h in hits)
        {
            if (h.collider != null && !h.collider.isTrigger)
                return h.point.y;
        }

        return transform.position.y;
    }

    // hurts the warrior if he stands in the box (once per call)
    public static bool DamagePlayerInBox(Vector2 center, Vector2 size, float damage)
    {
        Collider2D[] found = Physics2D.OverlapBoxAll(center, size, 0f);

        foreach (Collider2D c in found)
        {
            if (c == null)
                continue;

            Transform root = c.transform.root;

            if (!root.CompareTag("Player"))
                continue;

            root.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            return true;
        }

        return false;
    }

    // ============================================================
    // TAKING DAMAGE
    // ============================================================

    public void TakeDamage(float damage)
    {
        if (state == BossState.Dead)
            return;

        // a hit before the fight starts wakes him up
        if (state == BossState.Dormant)
        {
            state = BossState.Idle;
            recoverTimer = 0.3f;
        }

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        int phase = GetPhase();

        if (phase > lastPhase)
        {
            lastPhase = phase;
            phaseStaggerPending = true;

        }
        else if (state == BossState.Idle && hurtTimer <= 0f && !EnemyCombat.StaggerWhenHit)
        {
            // a short flinch while he is standing around; it never interrupts an attack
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
        state = BossState.Hurt;
        SetWalking(false);
        PlayState("Ignivar_Hurt");

        yield return new WaitForSeconds(0.5f);

        if (state == BossState.Dead)
            yield break;

        state = BossState.Idle;
        recoverTimer = 0.3f;
        PlayState("Ignivar_Idle");
    }

    // ============================================================
    // DEATH
    // ============================================================

    private void Die()
    {
        state = BossState.Dead;
        StopAllCoroutines();

        desiredVx = 0f;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetBool(IsMovingHash, false);

        PlayState("Ignivar_Death");

        EnemyCorpse.Leave(gameObject);    // the body stays on the floor for a while

        StartCoroutine(FadeAwayRoutine());
    }

    // the burnt-out body lies there, then slowly fades away
    private IEnumerator FadeAwayRoutine()
    {
        yield return new WaitForSeconds(4.5f);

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

    // ============================================================
    // PUBLIC (health bar, enemy counter)
    // ============================================================

    public float GetCurrentHealth() { return currentHealth; }
    public float GetMaxHealth() { return maxHealth; }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, wakeRange);

        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(arenaMinX, transform.position.y - 2f), new Vector3(arenaMinX, transform.position.y + 6f));
        Gizmos.DrawLine(new Vector3(arenaMaxX, transform.position.y - 2f), new Vector3(arenaMaxX, transform.position.y + 6f));
    }
}
