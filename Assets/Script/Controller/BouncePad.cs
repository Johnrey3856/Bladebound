using System.Collections;
using UnityEngine;

// =============================================================
// BOUNCE PAD  (the spring)
//
// Land on it (or walk onto it) and it launches you upward.
// You can steer in the air, and you keep your double jump, so you
// can reach ledges that are far too high for a normal jump.
//
//   bounceVelocity   about 19 launches you roughly 6 units up
// =============================================================

public class BouncePad : MonoBehaviour
{
    public float bounceVelocity = 19f;
    public float cooldown = 0.25f;

    private float nextBounce;
    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;

        if (body == null || !other.CompareTag("Player"))
            return;

        if (Time.time < nextBounce)
            return;

        // only when coming down onto it or standing on it, not when already flying up past it
        if (body.linearVelocity.y > 3f)
            return;

        nextBounce = Time.time + cooldown;

        body.linearVelocity = new Vector2(body.linearVelocity.x, bounceVelocity);

        StopAllCoroutines();
        StartCoroutine(Squash());
    }

    // the spring squashes flat and pops back
    private IEnumerator Squash()
    {
        float t = 0f;

        while (t < 0.18f)
        {
            t += Time.deltaTime;

            float k = t / 0.18f;
            float stretch = k < 0.4f ? Mathf.Lerp(1f, 0.55f, k / 0.4f) : Mathf.Lerp(0.55f, 1.15f, (k - 0.4f) / 0.6f);

            transform.localScale = new Vector3(baseScale.x * (2f - stretch), baseScale.y * stretch, baseScale.z);

            yield return null;
        }

        transform.localScale = baseScale;
    }
}
