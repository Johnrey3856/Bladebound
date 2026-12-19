using UnityEngine;

// =============================================================
// FLAME JET
//
// A fire trap that works in a cycle:
//   OFF      (grey, harmless)
//   WARNING  (flickers orange: it is about to ignite!)
//   ON       (bright and burning: hurts anyone touching it)
// Put it on an object with a SpriteRenderer, a trigger collider
// and a TrapDamage. The collider is only switched on while burning.
// =============================================================

public class FlameJet : MonoBehaviour
{
    public float offTime = 2.0f;
    public float warningTime = 0.7f;
    public float onTime = 1.5f;

    [Tooltip("0..1: where in the cycle it starts, so jets do not burn in step")]
    [Range(0f, 1f)] public float phase = 0f;

    private SpriteRenderer sprite;
    private Collider2D burn;
    private Vector3 baseScale;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        burn = GetComponent<Collider2D>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        float cycle = offTime + warningTime + onTime;
        float t = (Time.time + phase * cycle) % cycle;

        bool burning = t >= offTime + warningTime;
        bool warning = !burning && t >= offTime;

        if (burn != null)
            burn.enabled = burning;

        if (sprite == null)
            return;

        if (burning)
        {
            sprite.color = Color.white;

            float pulse = 1f + Mathf.Sin(Time.time * 30f) * 0.025f;
            transform.localScale = baseScale * pulse;
        }
        else if (warning)
        {
            float flicker = Mathf.PingPong(Time.time * 12f, 1f);
            sprite.color = Color.Lerp(new Color(0.55f, 0.5f, 0.5f), new Color(1f, 0.7f, 0.45f), flicker);
            transform.localScale = baseScale;
        }
        else
        {
            sprite.color = new Color(0.5f, 0.5f, 0.55f, 1f);
            transform.localScale = baseScale;
        }
    }
}
