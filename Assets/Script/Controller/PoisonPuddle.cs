using UnityEngine;

// =============================================================
// POISON PUDDLE
//
// A pool of toxic slime left behind by the Toxic Toad. It grows
// for a moment, stays for a few seconds, then fades away. Standing
// in it hurts a little, again and again, so step out quickly.
//
//   damage     hurt per tick while you stand in it
//   interval   seconds between ticks
//   lifetime   how long it lasts
// =============================================================

public class PoisonPuddle : MonoBehaviour
{
    public float damage = 4f;
    public float interval = 0.7f;
    public float lifetime = 4f;
    public Sprite[] frames;
    public float fps = 6f;

    private SpriteRenderer sprite;
    private float age;
    private float nextHit;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();

        if (sprite != null && frames != null && frames.Length > 0)
            sprite.sprite = frames[0];
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (sprite != null && frames != null && frames.Length > 0)
        {
            // it spreads out through its frames, then stays as the biggest one
            int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(age * fps));
            sprite.sprite = frames[index];

            // and fades away at the end
            float fadeStart = lifetime - 0.9f;

            if (age > fadeStart)
            {
                Color c = sprite.color;
                c.a = Mathf.Lerp(1f, 0f, (age - fadeStart) / 0.9f);
                sprite.color = c;
            }
        }

        if (age >= lifetime)
            Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || Time.time < nextHit)
            return;

        nextHit = Time.time + interval;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        if (health != null)
            health.TakeDamage(damage);
    }
}
