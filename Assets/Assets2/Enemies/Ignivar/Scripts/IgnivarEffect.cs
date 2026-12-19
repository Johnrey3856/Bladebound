using System.Collections.Generic;
using UnityEngine;

// =============================================================
// IGNIVAR EFFECT
//
// One small flame effect made of sprite frames: a slash crescent, a lava
// geyser, a fireball, a dust puff, the blast of a meteor...
// Every effect can also hurt the warrior (a box that is "live" only
// during some of its frames) and can move (fireballs).
// Ignivar builds these while he fights - there is nothing to place by hand.
// =============================================================

public class IgnivarEffect : MonoBehaviour
{
    [Header("Animation")]
    public Sprite[] frames;
    public float fps = 12f;
    public bool loop;
    [Tooltip("How long the very first frame is held (a warning before a geyser).")]
    public float firstFrameHold;
    [Tooltip("0 = the effect disappears when its animation ends.")]
    public float lifetime;

    [Header("Movement")]
    public Vector2 velocity;

    [Header("Damage")]
    public float damage;
    public Vector2 hitSize = Vector2.one;
    public Vector2 hitOffset;
    public int damageFromFrame;
    public int damageToFrame = 999;
    public bool vanishOnPlayerHit;
    public bool explodeOnGround;
    public LayerMask groundMask;

    [Header("Impact (fireballs)")]
    public Sprite[] impactFrames;
    public float impactFps = 16f;
    public float impactScale = 1f;

    private SpriteRenderer sr;
    private float age;
    private bool hasHit;
    private bool dying;

    private static Sprite ring;

    // ---------------------------------------------------------
    // CREATE
    // ---------------------------------------------------------

    public static IgnivarEffect Create(string name, Sprite[] frames, Vector3 position, Vector2 scale, float fps, int sortingOrder = 6)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

        IgnivarEffect e = go.AddComponent<IgnivarEffect>();
        e.frames = frames;
        e.fps = fps;

        e.sr = go.AddComponent<SpriteRenderer>();
        e.sr.sortingOrder = sortingOrder;

        if (frames != null && frames.Length > 0)
            e.sr.sprite = frames[0];

        return e;
    }

    // a flat glowing ring on the ground that warns where something will land
    public static GameObject CreateWarningRing(Vector3 position, float width, float seconds)
    {
        if (ring == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f + 0.5f) / (size / 2f);
                    float dy = (y - size / 2f + 0.5f) / (size / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    float edge = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.14f);
                    float fill = d < 0.86f ? 0.22f : 0f;
                    float a = Mathf.Max(edge, fill);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            ring = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
        }

        GameObject go = new GameObject("Ignivar Warning");
        go.transform.position = position;
        go.transform.localScale = new Vector3(width, width * 0.28f, 1f);

        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = ring;
        r.color = new Color(1f, 0.35f, 0.1f, 0.7f);
        r.sortingOrder = 4;

        IgnivarWarning w = go.AddComponent<IgnivarWarning>();
        w.life = seconds;

        return go;
    }

    // ---------------------------------------------------------
    // UPDATE
    // ---------------------------------------------------------

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (sr == null)
            return;

        age += Time.deltaTime;

        if (velocity != Vector2.zero)
            transform.position += (Vector3)(velocity * Time.deltaTime);

        int frame = CurrentFrame();

        if (frames != null && frames.Length > 0)
        {
            if (!loop && frame >= frames.Length && lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            sr.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        }

        if (lifetime > 0f && age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (dying)
            return;

        if (damage > 0f && !hasHit && frame >= damageFromFrame && frame <= damageToFrame)
            CheckHit();

        if (explodeOnGround && !dying && groundMask.value != 0)
        {
            Collider2D g = Physics2D.OverlapCircle(transform.position, 0.35f, groundMask);

            if (g != null && !g.isTrigger)
                Explode();
        }
    }

    private int CurrentFrame()
    {
        if (frames == null || frames.Length == 0)
            return 0;

        if (firstFrameHold > 0f)
        {
            if (age < firstFrameHold)
                return 0;

            int f = 1 + Mathf.FloorToInt((age - firstFrameHold) * fps);
            return loop ? f % frames.Length : f;
        }

        int index = Mathf.FloorToInt(age * fps);
        return loop ? index % frames.Length : index;
    }

    // ---------------------------------------------------------
    // HIT THE WARRIOR
    // ---------------------------------------------------------

    private void CheckHit()
    {
        float side = Mathf.Sign(transform.localScale.x);
        Vector2 center = (Vector2)transform.position + new Vector2(hitOffset.x * side, hitOffset.y);

        if (!IgnivarAI.DamagePlayerInBox(center, hitSize, damage))
            return;

        hasHit = true;

        if (vanishOnPlayerHit)
            Explode();
    }

    private void Explode()
    {
        if (dying)
            return;

        dying = true;
        velocity = Vector2.zero;

        if (impactFrames != null && impactFrames.Length > 0)
        {
            IgnivarEffect fx = Create("Ignivar Impact", impactFrames, transform.position, new Vector2(impactScale, impactScale), impactFps, 7);
            fx.lifetime = 0f;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        float side = Mathf.Sign(transform.localScale.x);
        Gizmos.DrawWireCube(transform.position + new Vector3(hitOffset.x * side, hitOffset.y, 0f), hitSize);
    }
}

// pulses and fades out a warning ring
public class IgnivarWarning : MonoBehaviour
{
    public float life = 1f;

    private float age;
    private SpriteRenderer sr;
    private Vector3 baseScale;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }

        float t = age / life;
        float pulse = 1f + Mathf.Sin(age * 18f) * 0.06f;
        transform.localScale = baseScale * pulse * Mathf.Lerp(1.15f, 0.9f, t);

        Color c = sr.color;
        c.a = Mathf.Lerp(0.35f, 0.85f, t);
        sr.color = c;
    }
}

// =============================================================
// IGNIVAR METEOR
// A meteor falls from the sky on a slant, then bursts where the
// warning ring was. The burst hurts the warrior once.
// =============================================================

public class IgnivarMeteor : MonoBehaviour
{
    private Sprite[] fallFrames;
    private Sprite[] hitFrames;
    private Vector3 from;
    private Vector3 target;
    private float fallTime;
    private float damage;
    private Vector2 blastSize;
    private float scale;
    private bool flipped;

    private float age;
    private bool landed;
    private float landedAt;
    private bool damaged;
    private SpriteRenderer sr;
    private GameObject warning;

    public static void Launch(Sprite[] fall, Sprite[] hit, Vector3 from, Vector3 target, float fallTime,
                              float damage, Vector2 blastSize, float scale, bool flipped)
    {
        GameObject go = new GameObject("Ignivar Meteor");
        go.transform.position = from;

        IgnivarMeteor m = go.AddComponent<IgnivarMeteor>();
        m.fallFrames = fall;
        m.hitFrames = hit;
        m.from = from;
        m.target = target;
        m.fallTime = fallTime;
        m.damage = damage;
        m.blastSize = blastSize;
        m.scale = scale;
        m.flipped = flipped;

        m.sr = go.AddComponent<SpriteRenderer>();
        m.sr.sortingOrder = 8;
        m.sr.sprite = fall[0];

        go.transform.localScale = new Vector3(flipped ? -scale : scale, scale, 1f);

        m.warning = IgnivarEffect.CreateWarningRing(target, blastSize.x * 0.9f, fallTime);
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (!landed)
        {
            float t = Mathf.Clamp01(age / fallTime);
            transform.position = Vector3.Lerp(from, target + Vector3.up * 0.9f, t * t * 0.4f + t * 0.6f);

            int i = Mathf.FloorToInt(age * 14f) % fallFrames.Length;
            sr.sprite = fallFrames[i];

            if (t >= 1f)
                Land();

            return;
        }

        float since = Time.time - landedAt;
        int frame = Mathf.FloorToInt(since * 14f);

        if (frame >= hitFrames.Length)
        {
            Destroy(gameObject);
            return;
        }

        sr.sprite = hitFrames[frame];

        if (!damaged && frame <= 1)
        {
            damaged = IgnivarAI.DamagePlayerInBox((Vector2)target + new Vector2(0f, blastSize.y * 0.5f), blastSize, damage);
        }
    }

    private void Land()
    {
        landed = true;
        landedAt = Time.time;
        transform.position = target;
        transform.localScale = new Vector3(flipped ? -scale * 1.1f : scale * 1.1f, scale * 1.1f, 1f);

        if (warning != null)
            Destroy(warning);
    }

    private void OnDestroy()
    {
        if (warning != null)
            Destroy(warning);
    }
}
