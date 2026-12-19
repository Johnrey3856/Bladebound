using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =============================================================
// CYBER OVERLORD  (Level 12 final boss)
//
// A giant neon mecha that guards the boss area. It is drawn from
// picture strips (no Animator): idle, walk, hurt, death and one body
// animation per skill. Skills:
//
//   PLASMA SLASH     lunges and cuts with a huge plasma arc (close range)
//   PLASMA CANNON    charges the arm cannon and fires a sweeping beam
//   CYBER BARRAGE    fans out volleys of plasma bolts
//   DRONE DEPLOYMENT launches hunter drones that hover, lock on and dive
//   SYSTEM OVERLOAD  (at 50% and 20% health) charges up, then plasma
//                    pillars erupt across the arena - find the safe gap.
//                    It also enrages the boss (faster, shorter cooldowns).
//
// Being hit never interrupts an attack (it only flashes red).
// =============================================================

public class CyberOverlordAI : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 800f;

    [Header("Attack")]
    public float damage = 18f;
    public float attackCooldown = 1.7f;

    [Header("Self destruct (when it dies)")]
    public float selfDestructTime = 3f;
    public float selfDestructRadius = 9f;
    [Range(0f, 1f)] public float selfDestructPercent = 0.7f;   // blast takes this share of the player's MAX health

    [Header("Moving")]
    public float detectionRange = 50f;
    public float walkSpeed = 2.4f;
    public float arenaHalfWidth = 32f;

    [Header("Plasma bolts")]
    public GameObject boltPrefab;
    public float boltSpeed = 11f;
    public float boltScale = 2.4f;

    [Header("Body pictures (set by the builder)")]
    public Sprite[] idle;
    public Sprite[] walk;
    public Sprite[] hurt;
    public Sprite[] death;
    public Sprite[] slash;
    public Sprite[] cannon;
    public Sprite[] droneBody;
    public Sprite[] barrage;
    public Sprite[] overload;

    [Header("Effect pictures (set by the builder)")]
    public Sprite[] slashArc;
    public Sprite[] cannonFx;      // 0 = beam, 1 = charge orb
    public Sprite[] droneIdle;
    public Sprite[] droneDash;
    public Sprite[] barrageBolt;
    public Sprite[] pillar;
    public Sprite[] ring;

    public SpriteRenderer spriteRenderer;

    private float currentHealth;
    private bool dead;
    private bool busy;
    private float cooldown;
    private int facing = -1;
    private bool moving;
    private bool enraged;
    private int overloadStage;
    private int lastSkill = -1;
    private float hurtStart = -10f;
    private float nextHurt;
    private float animClock;

    private Transform player;
    private Rigidbody2D body;
    private Collider2D[] solids;
    private Color baseColor = Color.white;
    private Vector3 home;

    // heavy: it gives way very slowly
    public static float BodyResistance(GameObject enemy)
    {
        return 0.04f;
    }

    private float U
    {
        get { return Mathf.Abs(transform.localScale.y) / 2f; }
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        body = GetComponent<Rigidbody2D>();
        solids = GetComponentsInChildren<Collider2D>();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;

        cooldown = 1.5f;
    }

    private void Start()
    {
        home = transform.position;
        if (idle != null && idle.Length > 0) Show(idle[0]);
    }

    private void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found != null) player = found.transform;
    }

    private void Show(Sprite s)
    {
        if (spriteRenderer != null && s != null) spriteRenderer.sprite = s;
    }

    private void Update()
    {
        if (dead) return;

        if (player == null) FindPlayer();

        cooldown -= Time.deltaTime;

        if (player != null && !busy)
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.5f) facing = dx > 0f ? 1 : -1;
        }

        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0;

        if (busy) return;

        animClock += Time.deltaTime;

        if (hurt != null && hurt.Length > 0 && Time.time - hurtStart < hurt.Length / 14f)
        {
            int i = Mathf.Clamp((int)((Time.time - hurtStart) * 14f), 0, hurt.Length - 1);
            Show(hurt[i]);
        }
        else if (moving && walk != null && walk.Length > 0)
        {
            Show(walk[(int)(animClock * 9f) % walk.Length]);
        }
        else if (idle != null && idle.Length > 0)
        {
            Show(idle[(int)(animClock * 7f) % idle.Length]);
        }
    }

    private void FixedUpdate()
    {
        if (dead || body == null || busy) return;

        if (player == null) { Stop(); return; }

        if (Time.time - hurtStart < 0.3f) { Stop(); return; }

        float dx = player.position.x - transform.position.x;
        float dy = player.position.y - transform.position.y;
        bool near = Mathf.Abs(dx) <= detectionRange && Mathf.Abs(dy) <= 14f;

        if (!near) { Stop(); return; }

        float dir = Mathf.Sign(dx);
        float dist = Mathf.Abs(dx);

        if (cooldown <= 0f)
        {
            Decide(dist, dy);
            if (busy) return;
        }

        float speed = walkSpeed * (enraged ? 1.35f : 1f);
        float want = 5.5f * U;
        bool inArena = Mathf.Abs(transform.position.x + dir * 0.5f - home.x) <= arenaHalfWidth;

        if (dist > want && inArena)
        {
            body.linearVelocity = new Vector2(dir * speed, body.linearVelocity.y);
            moving = true;
        }
        else
        {
            Stop();
        }
    }

    private void Stop()
    {
        if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        moving = false;
    }

    // =========================================================
    // PICKING A SKILL
    // =========================================================

    private void Decide(float dist, float dy)
    {
        float hp = currentHealth / maxHealth;

        if (overloadStage == 0 && hp <= 0.5f) { overloadStage = 1; StartCoroutine(SystemOverload()); return; }
        if (overloadStage == 1 && hp <= 0.2f) { overloadStage = 2; StartCoroutine(SystemOverload()); return; }

        float u = U;
        float[] w = new float[4];   // 0 slash, 1 cannon, 2 barrage, 3 drones

        if (dist < 8f * u && Mathf.Abs(dy) < 4f * u)
        {
            w[0] = 6f; w[1] = 1f; w[2] = 2f; w[3] = 1f;
        }
        else if (dist < 18f * u)
        {
            w[0] = dist < 11f * u ? 1.5f : 0f; w[1] = 3f; w[2] = 3f; w[3] = 2.5f;
        }
        else
        {
            w[1] = 3f; w[2] = 3f; w[3] = 3f;
        }

        if (lastSkill >= 0) w[lastSkill] *= 0.25f;

        float total = 0f; for (int i = 0; i < 4; i++) total += w[i];
        float roll = UnityEngine.Random.value * total; int pick = 0;
        for (int i = 0; i < 4; i++) { roll -= w[i]; if (roll <= 0f) { pick = i; break; } }

        lastSkill = pick;

        if (pick == 0) StartCoroutine(PlasmaSlash());
        else if (pick == 1) StartCoroutine(PlasmaCannon());
        else if (pick == 2) StartCoroutine(CyberBarrage());
        else StartCoroutine(DroneDeployment());
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private void FaceTarget()
    {
        if (player != null) facing = player.position.x > transform.position.x ? 1 : -1;
        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0;
    }

    private void HurtPlayer(float amount)
    {
        if (player == null) return;
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.TakeDamage(amount);
    }

    private IEnumerator Frames(Sprite[] frames, float fps, Action<int> onFrame)
    {
        if (frames == null) yield break;

        for (int i = 0; i < frames.Length; i++)
        {
            if (dead) yield break;
            Show(frames[i]);
            if (onFrame != null) onFrame(i);
            yield return new WaitForSeconds(1f / fps);
        }
    }

    private float Pace(float seconds)
    {
        return enraged ? seconds * 0.8f : seconds;
    }

    private OverlordFx Fx(Sprite s, Vector3 pos, Vector3 scale, float life, float fadeIn, int order, Color color)
    {
        GameObject go = new GameObject("OverlordFx");
        go.transform.position = pos;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        sr.color = color;
        OverlordFx fx = go.AddComponent<OverlordFx>();
        fx.life = life;
        fx.fadeIn = fadeIn;
        return fx;
    }

    private Vector3 FacingScale(float sx, float sy)
    {
        return new Vector3(sx * facing, sy, 1f);
    }

    private static float PointSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }

    // =========================================================
    // PLASMA SLASH
    // =========================================================

    private IEnumerator PlasmaSlash()
    {
        busy = true; moving = false; Stop();
        FaceTarget();
        float u = U;

        yield return Frames(slash, Pace(1f) * 8f, delegate (int i)
        {
            if (i == 3) { EnemySfx.Play(SfxRole.Slice, transform.position, 1f, 0.55f); EnemySfx.Play(SfxRole.Ambush, transform.position, 0.8f, 0.7f); StartCoroutine(Lunge(Pace(0.22f), 13f * u)); }

            if (i == 4)
            {
                if (slashArc != null && slashArc.Length > 0)
                    Fx(slashArc[0], transform.position + new Vector3(facing * 3.8f * u, 2.6f * u, 0f), FacingScale(1.5f * u, 1.5f * u), 0.35f, 0.04f, 4, Color.white);

                float dx = player != null ? (player.position.x - transform.position.x) * facing : 99f;
                float dy = player != null ? player.position.y - transform.position.y : 99f;
                if (dx > -1.5f * u && dx < 8.2f * u && Mathf.Abs(dy) < 5f * u) HurtPlayer(damage * 1.3f);
            }
        });

        yield return new WaitForSeconds(Pace(0.35f));
        busy = false;
        cooldown = Pace(attackCooldown);
    }

    private IEnumerator Lunge(float time, float speed)
    {
        float t = 0f;
        while (t < time && !dead)
        {
            body.linearVelocity = new Vector2(facing * speed, body.linearVelocity.y);
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        Stop();
    }

    // =========================================================
    // PLASMA CANNON  (sweeping beam)
    // =========================================================

    private IEnumerator PlasmaCannon()
    {
        busy = true; moving = false; Stop();
        FaceTarget();
        float u = U;
        Vector3 muzzle = transform.position + new Vector3(facing * 1.9f * u, 1.75f * u, 0f);
        OverlordFx orb = null;
        EnemySfx.Play(SfxRole.SpellCast, transform.position, 1f, 0.7f);

        yield return Frames(cannon, Pace(1f) * 8f, delegate (int i)
        {
            if (i == 3 && cannonFx != null && cannonFx.Length > 1)
                orb = Fx(cannonFx[1], muzzle, Vector3.one * 0.5f * u, 1.0f, 0.1f, 4, Color.white);
        });

        if (orb != null) Destroy(orb.gameObject);

        EnemySfx.Play(SfxRole.FireBeam, transform.position, 1f, 0.8f, 3f);
        EnemySfx.Play(SfxRole.Beam, transform.position, 0.9f, 0.7f, 3f);
        // fire: a long beam that sweeps downward
        GameObject pivot = new GameObject("OverlordFx");
        pivot.transform.position = muzzle;
        float length = 26f;

        if (cannonFx != null && cannonFx.Length > 0)
        {
            GameObject beam = new GameObject("OverlordFx");
            beam.transform.SetParent(pivot.transform, false);
            SpriteRenderer sr = beam.AddComponent<SpriteRenderer>();
            sr.sprite = cannonFx[0];
            sr.sortingOrder = 4;
            float natural = cannonFx[0].rect.width / cannonFx[0].pixelsPerUnit;
            beam.transform.localPosition = new Vector3(facing * length * 0.5f, 0f, 0f);
            beam.transform.localScale = new Vector3(length / natural * facing, 1.1f * u, 1f);
        }

        float dur = Pace(1.1f);
        OverlordFx guard = pivot.AddComponent<OverlordFx>();   // safety: never leaves a beam behind
        guard.life = dur + 1f;
        float t = 0f; float tick = 0f;

        while (t < dur && !dead)
        {
            float k = t / dur;
            float ang = Mathf.Lerp(14f, -10f, k);
            pivot.transform.rotation = Quaternion.Euler(0f, 0f, facing > 0 ? ang : -ang);

            tick -= Time.deltaTime;
            if (tick <= 0f && player != null)
            {
                Vector2 a = muzzle;
                Vector2 dirv = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * facing, Mathf.Sin(ang * Mathf.Deg2Rad));
                Vector2 b = a + dirv * length;
                if (PointSegment((Vector2)player.position + Vector2.up * 0.6f, a, b) < 1.15f * u + 0.5f)
                {
                    HurtPlayer(damage * 0.55f);
                    tick = 0.3f;
                }
            }

            t += Time.deltaTime;
            yield return null;
        }

        Destroy(pivot);
        yield return new WaitForSeconds(Pace(0.4f));
        busy = false;
        cooldown = Pace(attackCooldown);
    }

    // =========================================================
    // CYBER BARRAGE
    // =========================================================

    private IEnumerator CyberBarrage()
    {
        busy = true; moving = false; Stop();
        FaceTarget();

        yield return Frames(barrage, Pace(1f) * 8f, delegate (int i)
        {
            if (i == 4) EnemySfx.Play(SfxRole.Laser, transform.position, 1f, 0.9f);
            if (i >= 4) FireFan(enraged ? 5 : 3);
        });

        yield return new WaitForSeconds(Pace(0.4f));
        busy = false;
        cooldown = Pace(attackCooldown);
    }

    private void FireFan(int count)
    {
        if (boltPrefab == null || player == null) return;

        float u = U;
        Vector3 from = transform.position + new Vector3(facing * 2.6f * u, 2.2f * u, 0f);
        Vector2 aim = (Vector2)(player.position + Vector3.up * 0.3f) - (Vector2)from;
        float baseAng = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        for (int i = 0; i < count; i++)
        {
            float off = count == 1 ? 0f : Mathf.Lerp(-16f, 16f, i / (float)(count - 1));
            float a = (baseAng + off) * Mathf.Deg2Rad;
            GameObject b = Instantiate(boltPrefab, from, Quaternion.identity);
            b.transform.localScale = Vector3.one * boltScale;

            SandWraithBolt bolt = b.GetComponent<SandWraithBolt>();
            if (bolt != null)
            {
                bolt.damage = damage * 0.6f;
                bolt.speed = boltSpeed;
                bolt.direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
        }
    }

    // =========================================================
    // DRONE DEPLOYMENT
    // =========================================================

    private IEnumerator DroneDeployment()
    {
        busy = true; moving = false; Stop();
        FaceTarget();
        float u = U;

        yield return Frames(droneBody, Pace(1f) * 7f, delegate (int i)
        {
            if (i == 4)
            {
                int n = enraged ? 4 : 3;
                EnemySfx.Play(SfxRole.Robot, transform.position, 1f, 0.9f, 1.8f);
                EnemySfx.Play(SfxRole.AirSpell, transform.position, 0.8f, 0.9f);
                for (int k = 0; k < n; k++)
                {
                    Vector3 pos = transform.position + new Vector3((k - (n - 1) * 0.5f) * 2.4f * u, 4.6f * u, 0f);
                    GameObject go = new GameObject("OverlordDrone");
                    go.transform.position = pos;
                    go.transform.localScale = Vector3.one * 2.2f * u;
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = 4;
                    OverlordDrone d = go.AddComponent<OverlordDrone>();
                    d.idleFrames = droneIdle; d.dashFrames = droneDash; d.burst = (cannonFx != null && cannonFx.Length > 1) ? cannonFx[1] : null;
                    d.player = player; d.damage = damage * 0.9f; d.delay = 0.9f + k * 0.45f; d.u = u;
                }
            }
        });

        yield return new WaitForSeconds(Pace(0.5f));
        busy = false;
        cooldown = Pace(attackCooldown);
    }

    // =========================================================
    // SYSTEM OVERLOAD (ultimate)
    // =========================================================

    private IEnumerator SystemOverload()
    {
        busy = true; moving = false; Stop();
        FaceTarget();
        float u = U;

        if (ring != null && ring.Length > 0)
            Fx(ring[0], transform.position + Vector3.up * 0.3f * u, Vector3.one * 2.4f * u, 1.8f, 0.2f, 1, Color.white);

        EnemySfx.Play(SfxRole.Roar, transform.position, 1f, 0.55f);
        EnemySfx.Play(SfxRole.Electric, transform.position, 1f, 0.7f);
        yield return Frames(overload, 3.2f, null);

        enraged = true;

        int rounds = overloadStage >= 2 ? 4 : 3;
        float spacing = 3.4f * u;
        int cols = 15;

        for (int r = 0; r < rounds; r++)
        {
            if (dead) yield break;

            float cx = Mathf.Clamp(player != null ? player.position.x : transform.position.x, home.x - arenaHalfWidth + 12f, home.x + arenaHalfWidth - 12f);
            int gap = UnityEngine.Random.Range(5, cols - 5);
            float groundY = transform.position.y;
            List<Vector3> spots = new List<Vector3>();

            for (int c = 0; c < cols; c++)
            {
                if (c == gap || c == gap + 1) continue;   // two-column safe gap
                spots.Add(new Vector3(cx + (c - cols / 2) * spacing, groundY, 0f));
            }

            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 p = spots[i];
                if (ring != null && ring.Length > 1)
                {
                    OverlordFx warn = Fx(ring[1], p + Vector3.up * 0.2f, new Vector3(1.7f * u, 0.8f * u, 1f), 0.75f, 0.1f, 1, new Color(1f, 0.5f, 1f, 0.9f));
                }
                StartCoroutine(Erupt(p, 0.75f, u));
            }

            yield return new WaitForSeconds(1.35f);
        }

        yield return new WaitForSeconds(0.5f);
        busy = false;
        cooldown = Pace(attackCooldown) * 0.6f;
    }

    private IEnumerator Erupt(Vector3 pos, float delay, float u)
    {
        yield return new WaitForSeconds(delay);

        if (dead) yield break;

        GameObject go = new GameObject("OverlordFx");
        go.transform.position = pos;
        EnemySfx.Play(SfxRole.MagicImpact, pos, 0.6f, 0.8f);
        go.transform.localScale = Vector3.one * 1.25f * u;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 4;
        OverlordFx fx = go.AddComponent<OverlordFx>();
        fx.frames = pillar; fx.fps = 16f; fx.life = pillar != null ? pillar.Length / 16f + 0.1f : 0.5f;

        if (player != null)
        {
            float dx = Mathf.Abs(player.position.x - pos.x);
            float dy = player.position.y - pos.y;
            if (dx < 1.5f * u && dy > -2f && dy < 7f * u) HurtPlayer(damage * 1.5f);
        }
    }

    // =========================================================
    // HEALTH
    // =========================================================

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);

        if (!busy && Time.time >= nextHurt && hurt != null && hurt.Length > 0)
        {
            hurtStart = Time.time;
            EnemySfx.Play(SfxRole.Robot, transform.position, 0.7f, 1.1f, 0.7f);
            nextHurt = Time.time + 1.4f;
        }

        StartCoroutine(FlashRed());

        if (currentHealth <= 0f) Die();
    }

    private IEnumerator FlashRed()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
        yield return new WaitForSeconds(0.08f);
        if (!dead) spriteRenderer.color = baseColor;
    }

    private void Die()
    {
        if (dead) return;
        dead = true;

        StopAllCoroutines();
        busy = true;

        foreach (OverlordFx f in FindObjectsByType<OverlordFx>(FindObjectsSortMode.None)) if (f != null) Destroy(f.gameObject);
        foreach (OverlordDrone d in FindObjectsByType<OverlordDrone>(FindObjectsSortMode.None)) if (d != null) Destroy(d.gameObject);

        if (body != null) { body.linearVelocity = Vector2.zero; body.bodyType = RigidbodyType2D.Kinematic; }
        foreach (Collider2D c in solids) if (c != null) c.enabled = false;
        if (spriteRenderer != null) spriteRenderer.color = baseColor;

        EnemySfx.Play(SfxRole.Roar, transform.position, 1f, 0.5f);
        EnemySfx.Play(SfxRole.Robot, transform.position, 1f, 0.6f, 2.5f);
        StartCoroutine(DeathRoutine());
    }

private IEnumerator DeathRoutine()
    {
        if (spriteRenderer != null) spriteRenderer.flipX = facing < 0;
        float floorY = spriteRenderer != null ? spriteRenderer.bounds.min.y : transform.position.y;   // where his feet stand
        // if he died in mid-air, settle him on the ground below instead
        foreach (RaycastHit2D h in Physics2D.RaycastAll(new Vector2(transform.position.x, floorY + 0.1f), Vector2.down, 12f))
        {
            if (h.collider == null || h.collider.isTrigger || h.collider.CompareTag("Player") || h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<PlayerHealth>() != null) continue;
            floorY = h.point.y;
            break;
        }

        if (death != null)
            for (int i = 0; i < death.Length; i++)
            {
                Show(death[i]);
                KeepFeetOnFloor(floorY);
                yield return new WaitForSeconds(1f / 7f);
            }

        // the wreck arms its reactor: warning ring, flashing, beeps, then a big blast
        yield return StartCoroutine(SelfDestruct());

        Destroy(gameObject);
    }

    // the death frames have a different size / pivot, which made the wreck sink through the floor
    private void KeepFeetOnFloor(float floorY)
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;
        float d = floorY - spriteRenderer.bounds.min.y;
        if (Mathf.Abs(d) > 0.001f) transform.position += new Vector3(0f, d, 0f);
    }

private IEnumerator SelfDestruct()
    {
        float u = U;
        float radius = selfDestructRadius * u;
        Vector3 basePos = transform.position;
        Vector3 center = basePos + Vector3.up * 1.5f * u;

        // red ring on the ground that shows how far the blast reaches
        if (ring != null && ring.Length > 0 && ring[0] != null)
        {
            float w = Mathf.Max(0.01f, ring[0].bounds.size.x);
            Fx(ring[0], center, Vector3.one * (radius * 2f / w), selfDestructTime + 0.1f, 0.25f, 1, new Color(1f, 0.15f, 0.1f, 0.3f));
        }

        float t = 0f, beep = 0f;
        while (t < selfDestructTime)
        {
            if (body != null) { if (body.bodyType != RigidbodyType2D.Kinematic) body.bodyType = RigidbodyType2D.Kinematic; body.linearVelocity = Vector2.zero; }   // stay put, whatever else touches the body
            t += Time.deltaTime;
            float f = Mathf.Clamp01(t / selfDestructTime);

            float rate = Mathf.Lerp(3f, 13f, f);
            bool on = Mathf.Repeat(t * rate, 1f) < 0.5f;
            if (spriteRenderer != null) spriteRenderer.color = on ? new Color(1f, 0.25f, 0.2f, 1f) : baseColor;

            // the wreck shakes harder as the timer runs out
            float sh = 0.04f * u * f;
            transform.position = basePos + new Vector3(UnityEngine.Random.Range(-sh, sh), UnityEngine.Random.Range(-sh, sh) * 0.5f, 0f);

            beep -= Time.deltaTime;
            if (beep <= 0f)
            {
                EnemySfx.Play(SfxRole.Laser, basePos, 1f, Mathf.Lerp(1.0f, 2.0f, f));
                beep = Mathf.Lerp(0.5f, 0.12f, f);
            }

            yield return null;
        }

        transform.position = basePos;
        if (spriteRenderer != null) { spriteRenderer.color = baseColor; spriteRenderer.enabled = false; }

        // BOOM
        EnemySfx.Play(SfxRole.MagicImpact, basePos, 1f, 0.45f);
        EnemySfx.Play(SfxRole.Electric, basePos, 1f, 0.55f);
        EnemySfx.Play(SfxRole.Roar, basePos, 1f, 0.5f);

        if (ring != null && ring.Length > 0 && ring[0] != null)
        {
            float w = Mathf.Max(0.01f, ring[0].bounds.size.x);
            for (int k = 0; k < 3; k++)
            {
                OverlordFx fx = Fx(ring[0], center, Vector3.one * (radius * (0.8f + k * 0.35f) / w), 0.7f + k * 0.15f, 0f, 6 + k, k == 0 ? Color.white : new Color(1f, 0.6f + k * 0.15f, 0.3f, 0.85f));
                if (fx != null) { fx.frames = ring; fx.fps = 14f; }
            }
        }

        if (pillar != null && pillar.Length > 0 && pillar[0] != null)
        {
            for (int k = 0; k < 7; k++)
            {
                float px = center.x + (k - 3) * radius * 0.28f;
                Fx(pillar[0], new Vector3(px, basePos.y + 1.8f * u, 0f), Vector3.one * 1.4f * u, 0.6f, 0f, 7, Color.white);
            }
        }

        // the blast takes 70% of max health; retry briefly so a hit-immunity window can't swallow it
        PlayerHealth ph = player != null ? player.GetComponent<PlayerHealth>() : null;
        if (ph != null && !ph.IsDead() && Vector2.Distance(player.position, center) < radius)
        {
            float dmg = ph.maxHealth * selfDestructPercent;
            PlayerGuard pg = player.GetComponent<PlayerGuard>();
            int before = ph.CurrentHealth;
            for (float w = 0f; w < 0.6f; w += 0.05f)
            {
                ph.TakeDamage(dmg);
                if (ph.IsDead() || ph.CurrentHealth < before || (pg != null && pg.IsGuarding)) break;
                yield return new WaitForSeconds(0.05f);
                if (player == null || Vector2.Distance(player.position, center) >= radius) break;
            }
        }

        yield return new WaitForSeconds(0.8f);
    }


    public float GetCurrentHealth() { return currentHealth; }
    public float GetMaxHealth() { return maxHealth; }
    public bool IsDead() { return dead; }
}

// a short-lived picture effect (fades in, optionally animates, then disappears)
public class OverlordFx : MonoBehaviour
{
    public float life = 0.5f;
    public float fadeIn = 0f;
    public Sprite[] frames;
    public float fps = 12f;

    private float t;
    private SpriteRenderer sr;
    private Color baseColor;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    private void Update()
    {
        t += Time.deltaTime;

        if (sr != null)
        {
            if (frames != null && frames.Length > 0)
                sr.sprite = frames[Mathf.Min(frames.Length - 1, (int)(t * fps))];

            float a = 1f;
            if (fadeIn > 0f && t < fadeIn) a = t / fadeIn;
            float fadeOut = Mathf.Min(0.25f, life * 0.4f);
            if (t > life - fadeOut) a = Mathf.Min(a, Mathf.Clamp01((life - t) / fadeOut));
            Color c = baseColor; c.a = baseColor.a * a; sr.color = c;
        }

        if (t >= life) Destroy(gameObject);
    }
}

// a hunter drone: hovers above the player, locks on (blinks), then dives and explodes
public class OverlordDrone : MonoBehaviour
{
    public Sprite[] idleFrames;
    public Sprite[] dashFrames;
    public Sprite burst;
    public Transform player;
    public float damage = 16f;
    public float delay = 1f;
    public float u = 1f;

    private float t;
    private SpriteRenderer sr;
    private int phase;
    private Vector2 target;
    private Vector2 diveDir;
    private float phaseTime;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        t += Time.deltaTime;
        phaseTime += Time.deltaTime;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            if (player == null) { Destroy(gameObject); return; }
        }

        if (phase == 0)
        {
            // hover above the player
            if (idleFrames != null && idleFrames.Length > 0) sr.sprite = idleFrames[(int)(t * 10f) % idleFrames.Length];
            Vector2 want = new Vector2(player.position.x, player.position.y + 4.5f * u);
            transform.position = Vector2.MoveTowards(transform.position, want, 7f * Time.deltaTime);
            sr.flipX = player.position.x < transform.position.x;

            if (phaseTime >= delay) { phase = 1; phaseTime = 0f; }
        }
        else if (phase == 1)
        {
            // lock on: blink red, then remember the spot
            if (idleFrames != null && idleFrames.Length > 0) sr.sprite = idleFrames[(int)(t * 16f) % idleFrames.Length];
            sr.color = ((int)(t * 20f) % 2 == 0) ? new Color(1f, 0.4f, 0.4f) : Color.white;
            target = (Vector2)player.position + Vector2.up * 0.3f;

            if (phaseTime >= 0.5f)
            {
                phase = 2; phaseTime = 0f;
                diveDir = (target - (Vector2)transform.position).normalized;
                sr.color = Color.white;
                sr.flipX = diveDir.x < 0f;
                float ang = Mathf.Atan2(diveDir.y, Mathf.Abs(diveDir.x)) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, diveDir.x < 0f ? -ang : ang);
            }
        }
        else if (phase == 2)
        {
            if (dashFrames != null && dashFrames.Length > 0) sr.sprite = dashFrames[(int)(t * 14f) % dashFrames.Length];
            transform.position += (Vector3)(diveDir * 17f * Time.deltaTime);

            bool close = Vector2.Distance(transform.position, player.position) < 1.5f * u;
            bool far = Vector2.Distance(transform.position, target) < 0.5f && phaseTime > 0.1f;

            if (close || far || phaseTime > 1.4f) Explode();
        }
    }

    private void Explode()
    {
        EnemySfx.Play(SfxRole.MagicImpact, transform.position, 1f, 0.5f);
        EnemySfx.Play(SfxRole.Electric, transform.position, 1f, 0.6f);
        if (player != null && Vector2.Distance(transform.position, player.position) < 1.9f * u)
        {
            PlayerHealth h = player.GetComponent<PlayerHealth>();
            if (h != null) h.TakeDamage(damage);
        }

        if (burst != null)
        {
            GameObject go = new GameObject("OverlordFx");
            go.transform.position = transform.position;
            go.transform.localScale = Vector3.one * 0.9f * u;
            SpriteRenderer s = go.AddComponent<SpriteRenderer>();
            s.sprite = burst; s.sortingOrder = 5;
            OverlordFx fx = go.AddComponent<OverlordFx>();
            fx.life = 0.3f;
        }

        Destroy(gameObject);
    }
}
