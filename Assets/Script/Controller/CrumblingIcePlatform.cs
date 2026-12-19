using System.Collections;
using UnityEngine;

// =============================================================
// CRUMBLING ICE PLATFORM
//
// Step on it and it starts to tremble. A moment later it breaks
// apart and you fall. After a few seconds it freezes back into
// place so the way is open again.
//
//   crumbleDelay   how long it trembles before it breaks
//   respawnTime    how long it stays broken
//   shake          how hard it trembles
// =============================================================

public class CrumblingIcePlatform : MonoBehaviour
{
    public float crumbleDelay = 0.7f;
    public float respawnTime = 4f;
    public float shake = 0.05f;

    private SpriteRenderer sprite;
    private Collider2D[] solids;
    private Vector3 home;
    private Color baseColor;
    private bool crumbling;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        solids = GetComponents<Collider2D>();
        home = transform.position;

        if (sprite != null)
            baseColor = sprite.color;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (crumbling || !collision.gameObject.CompareTag("Player"))
            return;

        // only when the player lands on TOP of it
        float top = float.MinValue;

        foreach (Collider2D c in solids)
        {
            if (c != null && !c.isTrigger)
                top = Mathf.Max(top, c.bounds.max.y);
        }

        if (collision.collider.bounds.min.y < top - 0.4f)
            return;

        StartCoroutine(Crumble());
    }

    private IEnumerator Crumble()
    {
        crumbling = true;

        // tremble
        float timer = 0f;

        while (timer < crumbleDelay)
        {
            timer += Time.deltaTime;

            transform.position = home + new Vector3(
                Random.Range(-shake, shake),
                Random.Range(-shake, shake),
                0f);

            yield return null;
        }

        transform.position = home;

        // break: the solid part vanishes at once, the picture fades quickly
        SetSolid(false);

        float fade = 0f;

        while (fade < 0.25f && sprite != null)
        {
            fade += Time.deltaTime;

            Color c = baseColor;
            c.a = Mathf.Lerp(1f, 0f, fade / 0.25f);
            sprite.color = c;

            yield return null;
        }

        if (sprite != null)
            sprite.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        // freeze back into place
        if (sprite != null)
        {
            sprite.enabled = true;

            float grow = 0f;

            while (grow < 0.4f)
            {
                grow += Time.deltaTime;

                Color c = baseColor;
                c.a = Mathf.Lerp(0f, 1f, grow / 0.4f);
                sprite.color = c;

                yield return null;
            }

            sprite.color = baseColor;
        }

        SetSolid(true);
        crumbling = false;
    }

    private void SetSolid(bool solid)
    {
        foreach (Collider2D c in solids)
        {
            if (c != null)
                c.enabled = solid;
        }
    }
}
