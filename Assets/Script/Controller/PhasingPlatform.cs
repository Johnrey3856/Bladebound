using UnityEngine;

// =============================================================
// PHASING PLATFORM  (a "hard-light" bridge)
//
// Fades in and out on a rhythm:
//   SOLID    (bright, you can stand on it)
//   WARNING  (flickers: it is about to vanish!)
//   GONE     (a faint ghost outline, you fall through)
// Neighbouring bridges use different "phase" values, so a wave of
// light travels along a row of them. Learn the rhythm and run with it.
//
//   onTime      seconds it stays solid (including the warning)
//   offTime     seconds it is gone
//   warningTime the flicker at the end of the solid time
//   phase       0..1, where in the cycle it starts
// =============================================================

public class PhasingPlatform : MonoBehaviour
{
    public float onTime = 2.4f;
    public float offTime = 1.6f;
    public float warningTime = 0.7f;

    [Range(0f, 1f)] public float phase = 0f;

    [Range(0f, 1f)] public float ghostAlpha = 0.16f;

    private SpriteRenderer sprite;
    private Collider2D[] solids;
    private Color baseColor;
    private bool wasSolid = true;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        solids = GetComponents<Collider2D>();

        if (sprite != null)
            baseColor = sprite.color;
    }

    private void Update()
    {
        float cycle = onTime + offTime;
        float t = (Time.time + phase * cycle) % cycle;

        bool solid = t < onTime;
        bool warning = solid && t > onTime - warningTime;

        if (solid != wasSolid || Time.frameCount < 3)
        {
            foreach (Collider2D c in solids)
            {
                if (c != null)
                    c.enabled = solid;
            }

            wasSolid = solid;
        }

        if (sprite == null)
            return;

        Color c2 = baseColor;

        if (!solid)
        {
            c2.a = ghostAlpha + Mathf.Sin(Time.time * 4f) * 0.03f;
        }
        else if (warning)
        {
            c2.a = Mathf.Lerp(0.35f, 1f, Mathf.PingPong(Time.time * 9f, 1f));
        }

        sprite.color = c2;
    }
}
