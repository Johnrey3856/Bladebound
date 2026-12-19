using UnityEngine;

// =============================================================
// SINKING PLATFORM  (quicksand)
//
// Stand on it and it slowly sinks into the sand. Step off and, after
// a moment, it rises back up. Keep moving: if you stand still too
// long it takes you down with it.
//
//   sinkDepth   how far it can sink
//   sinkSpeed   how fast it sinks while you stand on it
//   riseSpeed   how fast it comes back up
//   riseDelay   how long it waits (after you leave) before rising
// =============================================================

[RequireComponent(typeof(Rigidbody2D))]
public class SinkingPlatform : MonoBehaviour
{
    public float sinkDepth = 3.2f;
    public float sinkSpeed = 1.1f;
    public float riseSpeed = 2.2f;
    public float riseDelay = 0.7f;

    private Rigidbody2D body;
    private Collider2D[] solids;
    private SpriteRenderer sprite;
    private Color baseColor = Color.white;
    private Vector2 home;
    private float lastStood = -99f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        solids = GetComponents<Collider2D>();
        sprite = GetComponent<SpriteRenderer>();

        if (sprite != null)
            baseColor = sprite.color;

        home = body.position;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        float top = float.MinValue;

        foreach (Collider2D c in solids)
        {
            if (c != null && !c.isTrigger)
                top = Mathf.Max(top, c.bounds.max.y);
        }

        // only when standing on TOP of it
        if (collision.collider.bounds.min.y >= top - 0.4f)
            lastStood = Time.time;
    }

    private void FixedUpdate()
    {
        bool occupied = Time.time - lastStood < 0.2f;

        float targetY = occupied ? home.y - sinkDepth : home.y;
        float speed;

        if (occupied)
            speed = sinkSpeed;
        else if (Time.time - lastStood > riseDelay)
            speed = riseSpeed;
        else
            speed = 0f;

        float y = Mathf.MoveTowards(body.position.y, targetY, speed * Time.fixedDeltaTime);
        body.MovePosition(new Vector2(home.x, y));

        // it darkens as it sinks, so you can see how deep you are
        if (sprite != null)
        {
            float depth = Mathf.Clamp01((home.y - body.position.y) / Mathf.Max(0.1f, sinkDepth));
            sprite.color = Color.Lerp(baseColor, new Color(0.78f, 0.6f, 0.4f, baseColor.a), depth);
        }
    }
}
