using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum SkillKind { Wave, Pierce, Whirl, Slam, Rush }

/// <summary>One skill of a hero: its own key, sprites, damage and cooldown.</summary>
[System.Serializable]
public class HeroSkillDef
{
    public string title = "Skill";
    public Key key = Key.E;
    public SkillKind kind = SkillKind.Wave;
    public Sprite[] body;          // the hero's own casting pose frames
    public Sprite[] fx;            // the effect that comes out of the skill
    public float cooldown = 4f;
    public int damage = 30;
    public float bodyFps = 12f;
    public float fxFps = 16f;
    public int hitFrame = 1;       // body frame on which the effect is released
    public float range = 3f;       // reach / radius in world units
    public float height = 2f;
    public Color color = Color.white;
}

/// <summary>
/// Runs a hero's own skills (Spearman). Each skill has its own key, cooldown and hand-drawn frames.
/// The Warrior never gets this component.
/// </summary>
public class HeroSkillRunner : MonoBehaviour
{
    public HeroSkillDef[] skills;

    private PlayerController pc;
    private Animator anim;
    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private PlayerHealth health;
    private PlayerGuard guard;
    private SlashDamage slash;
    private float[] cd;
    private bool casting;
    private int castIndex = -1;
    private float savedGravity;

    public bool Casting { get { return casting; } }
    public float CooldownLeft(int i) { return cd != null && i < cd.Length ? cd[i] : 0f; }

    private float Dir { get { return sr != null && sr.flipX ? -1f : 1f; } }
    private float Scale { get { return Mathf.Abs(transform.lossyScale.x); } }

    private void Awake()
    {
        pc = GetComponent<PlayerController>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<PlayerHealth>();
        guard = GetComponent<PlayerGuard>();
        slash = GetComponentInChildren<SlashDamage>(true);
    }

    public void Init(HeroSkillDef[] defs)
    {
        skills = defs;
        cd = new float[defs != null ? defs.Length : 0];
    }

    private LayerMask EnemyMask
    {
        get { return slash != null ? slash.enemyLayer : (LayerMask)LayerMask.GetMask("Enemy"); }
    }

    private void Update()
    {
        if (skills == null) return;
        if (cd == null || cd.Length != skills.Length) cd = new float[skills.Length];
        for (int i = 0; i < cd.Length; i++) if (cd[i] > 0f) cd[i] -= Time.deltaTime;

        if (casting)
        {
            if (health != null && health.IsDead()) Abort();
            return;
        }
        if (Keyboard.current == null || Time.timeScale <= 0f) return;
        if (health != null && health.IsDead()) return;
        if (pc == null || !pc.enabled || pc.IsBusy || pc.inputLocked) return;
        if (guard != null && guard.enabled && guard.IsActive) return;

        for (int i = 0; i < skills.Length; i++)
        {
            if (cd[i] > 0f) continue;
            if (Keyboard.current[skills[i].key].wasPressedThisFrame)
            {
                StartCoroutine(Cast(i));
                break;
            }
        }
    }

    private void Begin(int i)
    {
        casting = true;
        castIndex = i;
        HeroSfx.Skill(i);
        pc.inputLocked = true;
        savedGravity = rb.gravityScale;
        if (anim != null) anim.enabled = false;
        if (health != null) health.SetInvincible(true);
    }

    private void Finish(bool cooldown)
    {
        if (!casting) return;
        casting = false;
        if (rb != null) rb.gravityScale = savedGravity;
        if (pc != null) pc.inputLocked = false;
        if (anim != null) anim.enabled = true;
        if (health != null) health.SetInvincible(false);
        if (cooldown && castIndex >= 0) cd[castIndex] = skills[castIndex].cooldown;
        castIndex = -1;
    }

    private void Abort()
    {
        StopAllCoroutines();
        Finish(false);
    }

    private void OnDisable()
    {
        if (casting) Abort();
    }

    // -------------------------------------------------------------
    private IEnumerator Frames(HeroSkillDef d, int from, int to, System.Action<int> onFrame)
    {
        float dt = 1f / Mathf.Max(1f, d.bodyFps);
        for (int f = from; f <= to && f < d.body.Length; f++)
        {
            sr.sprite = d.body[f];
            if (onFrame != null) onFrame(f);
            yield return new WaitForSeconds(dt);
        }
    }

    // The player controller rewrites horizontal velocity every physics step, so skills move the body directly
    private static readonly RaycastHit2D[] castHits = new RaycastHit2D[8];

    private void MoveX(float dx)
    {
        if (Mathf.Abs(dx) < 0.00001f) return;
        ContactFilter2D f = new ContactFilter2D();
        f.useTriggers = false;
        f.SetLayerMask(~EnemyMask.value);
        float sign = Mathf.Sign(dx);
        float allowed = Mathf.Abs(dx);
        int n = rb.Cast(new Vector2(sign, 0f), f, castHits, allowed);
        for (int i = 0; i < n; i++)
            allowed = Mathf.Min(allowed, Mathf.Max(0f, castHits[i].distance - 0.02f));
        Vector2 p = rb.position + new Vector2(sign * allowed, 0f);
        rb.position = p;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    private IEnumerator Lunge(float distance, float time)
    {
        float t = 0f;
        while (t < time)
        {
            float dt = Time.deltaTime;
            MoveX(distance * dt / time);
            t += dt;
            yield return null;
        }
    }

    private IEnumerator Cast(int i)
    {
        HeroSkillDef d = skills[i];
        if (d.body == null || d.body.Length == 0) yield break;
        Begin(i);

        switch (d.kind)
        {
            case SkillKind.Rush: yield return DoRush(d); break;
            case SkillKind.Pierce: yield return DoPierce(d); break;
            case SkillKind.Whirl: yield return DoWhirl(d); break;
            case SkillKind.Slam: yield return DoSlam(d); break;
            case SkillKind.Wave: yield return DoWave(d); break;
        }
        Finish(true);
    }

    // S1: a burst of spear energy around the hero
    // S5: Phantom Rush - dash straight through enemies leaving afterimages, ends in a starburst
    private IEnumerator DoRush(HeroSkillDef d)
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        sr.sprite = d.body[0];
        yield return new WaitForSeconds(1.5f / d.bodyFps);

        HashSet<Component> done = new HashSet<Component>();
        Sprite dashPose = d.body[Mathf.Min(2, d.body.Length - 1)];
        sr.sprite = dashPose;
        float t = 0f, ghostT = 0f, dur = d.range / 30f;
        if (d.fx != null && d.fx.Length > 1)
        {
            Sprite[] trail = new Sprite[] { d.fx[0], d.fx[1] };
            SpawnFx(d, transform.position + new Vector3(-Dir * 0.5f, 0.1f, 0f), trail, Dir, Scale);
        }
        while (t < dur)
        {
            MoveX(Dir * 30f * Time.deltaTime);
            Hit(d, transform.position, 0f, new Vector2(2.6f, d.height), done);
            ghostT -= Time.deltaTime;
            if (ghostT <= 0f) { SkillGhost.Spawn(sr, 0.4f, 0.25f); ghostT = 0.035f; }
            t += Time.deltaTime;
            yield return null;
        }
        rb.linearVelocity = Vector2.zero;
        if (d.fx != null && d.fx.Length > 0)
        {
            Sprite[] burst = new Sprite[] { d.fx[d.fx.Length - 1] };
            SpawnFx(d, transform.position + new Vector3(Dir * 1.0f, 0.1f, 0f), burst, Dir, Scale * 1.2f);
        }
        Hit(d, transform.position + new Vector3(Dir * 0.8f, 0f, 0f), 2.6f, null, done);
        sr.sprite = d.body[d.body.Length - 1];
        yield return new WaitForSeconds(0.25f);
    }

    // S2: a long piercing lunge forward
    // S2: Spear Dash - a thrust that fires a piercing arrow of light straight ahead
    private IEnumerator DoPierce(HeroSkillDef d)
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        yield return Frames(d, 0, d.body.Length - 1, f =>
        {
            if (f == d.hitFrame)
            {
                float fxW = (d.fx != null && d.fx.Length > 0 ? d.fx[0].bounds.size.x : 7f) * Scale;
                Vector3 c = transform.position + new Vector3(Dir * (fxW * 0.5f + 0.9f), 0.15f, 0f);
                SpawnFx(d, c, d.fx, Dir, Scale);
                Hit(d, c, 0f, new Vector2(fxW, d.height));
                StartCoroutine(Lunge(Dir * 2.2f, 0.18f));
            }
        });
        rb.linearVelocity = Vector2.zero;
    }

    // S3: a spinning whirlwind, hits several times
    // S3: Whirlwind - spins in place inside a tornado, hits several times
    private IEnumerator DoWhirl(HeroSkillDef d)
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        bool fxDone = false;
        float spin = 2f * d.body.Length / Mathf.Max(1f, d.bodyFps);
        for (int loop = 0; loop < 2; loop++)
        {
            yield return Frames(d, 0, d.body.Length - 1, f =>
            {
                if (f >= 1)
                {
                    Hit(d, transform.position, d.range, null);
                    if (!fxDone && d.fx != null && d.fx.Length > 1)
                    {
                        fxDone = true;
                        HeroSkillDef hold = new HeroSkillDef();
                        hold.title = d.title;
                        hold.fxFps = 1f / spin;
                        SpriteRenderer tr = SpawnFx(hold, transform.position + Vector3.down * 2.4f * Scale, new Sprite[] { d.fx[1] }, 1f, Scale);
                        if (tr != null)
                        {
                            tr.sortingLayerID = sr.sortingLayerID;
                            tr.sortingOrder = sr.sortingOrder - 1;
                            tr.color = new Color(1f, 1f, 1f, 0.8f);
                        }
                    }
                }
            });
        }
    }

    // S4: leap, then crash down with a ground impact
    // S4: Spear Slam - leap, then crash down with a ground impact
    // S4: Spear Slam - leap, then crash down with a ground impact
    private IEnumerator DoSlam(HeroSkillDef d)
    {
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;
        sr.sprite = d.body[0];
        yield return new WaitForSeconds(1f / d.bodyFps);

        rb.gravityScale = savedGravity;
        rb.linearVelocity = new Vector2(0f, 15f);
        sr.sprite = d.body[Mathf.Min(1, d.body.Length - 1)];
        float t = 0f;
        while (rb.linearVelocity.y > 0f && t < 1.2f) { MoveX(Dir * 2.5f * Time.deltaTime); t += Time.deltaTime; yield return null; }

        sr.sprite = d.body[d.body.Length - 1];
        rb.linearVelocity = new Vector2(0f, -28f);
        t = 0f;
        yield return null;
        while (!pc.IsGrounded && t < 2f) { MoveX(Dir * 2f * Time.deltaTime); t += Time.deltaTime; yield return null; }

        rb.linearVelocity = Vector2.zero;
        Vector3 feet = transform.position + Vector3.down * 2.4f * Scale;
        SpriteRenderer ir = SpawnFx(d, feet, d.fx, 1f, Scale);
        if (ir != null) { ir.sortingLayerID = sr.sortingLayerID; ir.sortingOrder = sr.sortingOrder - 1; }
        Hit(d, feet, d.range, null);
        yield return new WaitForSeconds(0.3f);
    }

    // S5: send a wave of spear light across the screen
    // S1: Crescent Slash - the slash sends a crescent of light flying forward
    private IEnumerator DoWave(HeroSkillDef d)
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        yield return Frames(d, 0, d.body.Length - 1, f =>
        {
            if (f == d.hitFrame)
            {
                GameObject go = new GameObject("Crescent Wave");
                go.transform.position = transform.position + new Vector3(Dir * 1.6f, 0.2f, 0f);
                SkillWave w = go.AddComponent<SkillWave>();
                w.Launch(d, Dir, Scale, EnemyMask);
                Hit(d, transform.position + new Vector3(Dir * 1.4f, 0.2f, 0f), 0f, new Vector2(3f, d.height));
            }
        });
    }

    // -------------------------------------------------------------
    public void Hit(HeroSkillDef d, Vector2 center, float radius, Vector2? box)
    {
        Hit(d, center, radius, box, new HashSet<Component>());
    }

    public void Hit(HeroSkillDef d, Vector2 center, float radius, Vector2? box, HashSet<Component> done)
    {
        Collider2D[] cols = box.HasValue
            ? Physics2D.OverlapBoxAll(center, box.Value, 0f, EnemyMask)
            : Physics2D.OverlapCircleAll(center, radius, EnemyMask);
        for (int k = 0; k < cols.Length; k++)
        {
            if (EnemyDamage.IsIgnoredTrigger(cols[k])) continue;
            Vector2 dir = ((Vector2)cols[k].bounds.center - center);
            dir = dir.sqrMagnitude < 0.01f ? new Vector2(Dir, 0f) : dir.normalized;
            EnemyDamage.TryDamage(cols[k], d.damage, dir, done, d.title);
        }
    }

    public static SpriteRenderer SpawnFx(HeroSkillDef d, Vector3 pos, Sprite[] frames, float dirX, float scale)
    {
        if (frames == null || frames.Length == 0) return null;
        GameObject go = new GameObject("SkillFx " + d.title);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sortingOrder = 30;
        r.flipX = dirX < 0f;
        SkillFxPlayer p = go.AddComponent<SkillFxPlayer>();
        p.Play(frames, d.fxFps);
        return r;
    }

    // -------------------------------------------------------------
    // HUD: Guard + the five skills, bottom-left (Spearman only)
    // -------------------------------------------------------------
    private GUIStyle keyStyle, nameStyle;

    private void OnGUI()
    {
        if (skills == null || Time.timeScale <= 0f) return;
        if (health != null && health.IsDead()) return;
        if (Event.current.type != EventType.Repaint) return;

        if (keyStyle == null)
        {
            keyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            nameStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
        }

        float s = Screen.height / 1080f;
        float size = 82f * s, gap = 12f * s;
        int total = skills.Length + 1;
        float x = 24f * s, y = Screen.height - 24f * s - size - 22f * s;
        Color blue = new Color(0.35f, 0.75f, 1f);

        for (int i = 0; i < total; i++)
        {
            Rect r = new Rect(x + i * (size + gap), y, size, size);
            bool isGuard = i == 0;
            HeroSkillDef d = isGuard ? null : skills[i - 1];
            float left = isGuard ? 0f : CooldownLeft(i - 1);
            bool ready = left <= 0f;
            bool active = !isGuard && casting && castIndex == i - 1;
            Color acc = isGuard ? blue : (d.color.a > 0f ? d.color : blue);

            GUI.color = new Color(acc.r, acc.g, acc.b, active ? 1f : 0.8f);
            GUI.DrawTexture(new Rect(r.x - 2f * s, r.y - 2f * s, r.width + 4f * s, r.height + 4f * s), Texture2D.whiteTexture);
            GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.92f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);

            Sprite ic = null;
            if (!isGuard && d.fx != null && d.fx.Length > 0) ic = d.fx[Mathf.Min(1, d.fx.Length - 1)];
            if (!isGuard && ic == null && d.body != null && d.body.Length > 0) ic = d.body[0];
            if (isGuard && guard != null && guard.hold != null && guard.hold.Length > 0) ic = guard.hold[0];
            if (ic != null)
            {
                Rect tr = ic.textureRect;
                Texture2D tex = ic.texture;
                Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                float asp = tr.width / tr.height;
                float w = size * 0.8f, h = w / asp;
                if (h > w) { h = size * 0.8f; w = h * asp; }
                GUI.color = new Color(1f, 1f, 1f, ready ? 1f : 0.35f);
                GUI.DrawTextureWithTexCoords(new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h), tex, uv);
            }

            if (!ready)
            {
                float f = Mathf.Clamp01(left / d.cooldown);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * f), Texture2D.whiteTexture);
                keyStyle.fontSize = Mathf.RoundToInt(24f * s);
                GUI.color = Color.white;
                GUI.Label(r, left.ToString("0.0"), keyStyle);
            }

            if (isGuard && guard != null)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 6f * s, r.width, 6f * s), Texture2D.whiteTexture);
                GUI.color = guard.IsBroken ? new Color(1f, 0.3f, 0.2f) : blue;
                GUI.DrawTexture(new Rect(r.x, r.yMax - 6f * s, r.width * guard.Meter01, 6f * s), Texture2D.whiteTexture);
            }

            string key = isGuard ? "Q" : d.key.ToString();
            keyStyle.fontSize = Mathf.RoundToInt(15f * s);
            GUI.color = Color.black;
            GUI.Label(new Rect(r.x + 5f * s, r.y + 3f * s, 22f * s, 20f * s), key, keyStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 4f * s, r.y + 2f * s, 22f * s, 20f * s), key, keyStyle);

            nameStyle.fontSize = Mathf.RoundToInt(10.5f * s);
            nameStyle.wordWrap = false;
            nameStyle.clipping = TextClipping.Overflow;
            GUI.color = new Color(acc.r, acc.g, acc.b, 1f);
            GUI.Label(new Rect(r.x - 8f * s, r.yMax + 4f * s, r.width + 16f * s, 20f * s), isGuard ? "GUARD" : d.title.ToUpper(), nameStyle);
        }
        GUI.color = Color.white;
    }
}

/// <summary>Plays a sprite strip once on its own GameObject, then destroys it.</summary>
public class SkillFxPlayer : MonoBehaviour
{
    private Sprite[] frames;
    private float fps;
    private float t;
    private SpriteRenderer r;

    public void Play(Sprite[] f, float rate)
    {
        frames = f; fps = Mathf.Max(1f, rate);
        r = GetComponent<SpriteRenderer>();
        r.sprite = frames[0];
    }

    private void Update()
    {
        t += Time.deltaTime;
        int i = Mathf.FloorToInt(t * fps);
        if (i >= frames.Length) { Destroy(gameObject); return; }
        r.sprite = frames[i];
    }
}

/// <summary>Fading afterimage of the hero (Phantom Rush).</summary>
public class SkillGhost : MonoBehaviour
{
    private SpriteRenderer r;
    private float life, t, a0;

    public static void Spawn(SpriteRenderer src, float alpha, float duration)
    {
        GameObject go = new GameObject("Afterimage");
        go.transform.position = src.transform.position;
        go.transform.localScale = src.transform.lossyScale;
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = src.sprite;
        r.flipX = src.flipX;
        r.sortingLayerID = src.sortingLayerID;
        r.sortingOrder = src.sortingOrder - 1;
        r.color = new Color(0.5f, 0.8f, 1f, alpha);
        SkillGhost g = go.AddComponent<SkillGhost>();
        g.r = r; g.life = duration; g.a0 = alpha;
    }

    private void Update()
    {
        t += Time.deltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        Color c = r.color; c.a = a0 * (1f - t / life); r.color = c;
    }
}

/// <summary>Travelling wave of light (skill 1).</summary>
public class SkillWave : MonoBehaviour
{
    private HeroSkillDef d;
    private float dir, scale, travelled;
    private LayerMask mask;
    private HashSet<Component> hit = new HashSet<Component>();
    private SpriteRenderer r;
    private float t;

    public void Launch(HeroSkillDef def, float direction, float sc, LayerMask enemies)
    {
        d = def; dir = direction; scale = sc; mask = enemies;
        transform.localScale = new Vector3(scale * 0.9f, scale * 0.9f, 1f);
        r = gameObject.AddComponent<SpriteRenderer>();
        r.sortingOrder = 30;
        r.flipX = dir < 0f;
        if (d.fx != null && d.fx.Length > 0) r.sprite = d.fx[0];
    }

    private void Update()
    {
        float step = 15f * Time.deltaTime;
        transform.position += new Vector3(dir * step, 0f, 0f);
        travelled += step;
        t += Time.deltaTime;
        if (d.fx != null && d.fx.Length > 0) r.sprite = d.fx[Mathf.FloorToInt(t * d.fxFps) % d.fx.Length];

        Vector2 size = new Vector2(2.2f * scale, d.height);
        Collider2D[] cols = Physics2D.OverlapBoxAll(transform.position, size, 0f, mask);
        for (int i = 0; i < cols.Length; i++)
        {
            if (EnemyDamage.IsIgnoredTrigger(cols[i])) continue;
            EnemyDamage.TryDamage(cols[i], d.damage, new Vector2(dir, 0f), hit, d.title);
        }

        if (travelled > d.range) Destroy(gameObject);
    }
}
