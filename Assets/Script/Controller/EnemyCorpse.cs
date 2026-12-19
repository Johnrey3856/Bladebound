using UnityEngine;

// =============================================================
// ENEMY CORPSE
//
// When an enemy dies its body does NOT vanish: it stays lying on
// the platform, on the last frame of its death animation.
//
// Every enemy calls   EnemyCorpse.Leave(gameObject)   where it used
// to destroy itself. This then:
//   - stops everything the enemy was doing (its attack boxes, its
//     leash, its health bar)
//   - lets the body FALL until it lands (a floating ghost or wraith
//     drops down onto the platform)
//   - makes the body harmless: it cannot be hit, blocked by, or
//     pushed by anything, and it does not count as an enemy any more
//   - then freezes it where it landed
//
// A body that falls far away (off the edge of the world) is removed.
// =============================================================

public class EnemyCorpse : MonoBehaviour
{
    private const float Gravity = 3f;
    private const float MinFallTime = 0.35f;
    private const float RestTime = 0.25f;
    private const float MaxTime = 4f;
    private const float FallLimit = 30f;

    private Rigidbody2D body;
    private Collider2D[] colliders;
    private float age;
    private float rest;
    private float startY;
    

    // the body stays this long (death animation, then the last frame) and then disappears
    public const float Lifetime = 3f;
    private const float FadeTime = 0.5f;

    // the warrior recovers this share of his max health for every enemy he kills
    public const float KillHealShare = 0.30f;
private bool settled;

    // call this where the enemy used to destroy itself
public static void Leave(GameObject enemy)
    {
        if (enemy == null)
            return;

        if (enemy.GetComponent<EnemyCorpse>() == null)
        {
            enemy.AddComponent<EnemyCorpse>();
            HealWarriorForKill();
        }
    }

    // killing an enemy gives back 30% of the warrior's life
    private static void HealWarriorForKill()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
            return;

        PlayerHealth health = playerObject.GetComponent<PlayerHealth>();

        if (health == null || health.IsDead() || health.CurrentHealth >= health.maxHealth)
            return;

        int before = health.CurrentHealth;
        health.Heal(Mathf.RoundToInt(health.maxHealth * KillHealShare));
        int gained = health.CurrentHealth - before;

        if (gained <= 0)
            return;

        HealPopup.Show(playerObject.transform, gained);
    }

    private void Start()
    {
        startY = transform.position.y;
        StartCoroutine(Vanish());

        // it is not an enemy any more: nothing can target or hit it
        gameObject.layer = 2;           // "Ignore Raycast": still lands on the ground, never hit by a sword
        gameObject.tag = "Untagged";

        // stop what the enemy was doing: a body in the dust pushes nothing and gives way to nothing
        EnemyBodyBoundary boundary = GetComponent<EnemyBodyBoundary>();

        if (boundary != null)
            Destroy(boundary);

        EnemyHealthBar bar = GetComponent<EnemyHealthBar>();

        if (bar != null)
            Destroy(bar);

        EnemyLeash leash = GetComponent<EnemyLeash>();

        if (leash != null)
            Destroy(leash);

        colliders = GetComponentsInChildren<Collider2D>(true);

        // attack boxes and other triggers are switched off; the body keeps one solid collider to land with
        foreach (Collider2D c in colliders)
        {
            if (c == null)
                continue;

            if (c.isTrigger)
                c.enabled = false;
            else
                c.enabled = true;
        }

        body = GetComponent<Rigidbody2D>();

        if (body == null)
        {
            // an enemy without physics is already where it should be
            Freeze();
            return;
        }

        // let it fall until it lands
        body.simulated = true;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = Gravity;
        body.linearVelocity = Vector2.zero;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        IgnoreEveryoneButTheGround();
    }

    // the body only lands on the ground: the warrior and other enemies pass through it
    private void IgnoreEveryoneButTheGround()
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");

        foreach (Collider2D other in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (other == null || other.transform.IsChildOf(transform))
                continue;

            bool isWarrior = other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null;
            bool isEnemy = other.CompareTag("Enemy") || (enemyLayer >= 0 && other.gameObject.layer == enemyLayer);
            bool isCorpse = other.GetComponentInParent<EnemyCorpse>() != null;

            if (!isWarrior && !isEnemy && !isCorpse)
                continue;

            foreach (Collider2D mine in colliders)
            {
                if (mine != null && mine.enabled && !mine.isTrigger)
                    Physics2D.IgnoreCollision(mine, other, true);
            }
        }
    }

    private void FixedUpdate()
    {
        if (settled || body == null)
            return;

        age += Time.fixedDeltaTime;

        // fell out of the world
        if (transform.position.y < startY - FallLimit)
        {
            Destroy(gameObject);
            return;
        }

        if (body.linearVelocity.sqrMagnitude < 0.0025f)
            rest += Time.fixedDeltaTime;
        else
            rest = 0f;

        if ((age > MinFallTime && rest >= RestTime) || age > MaxTime)
            Freeze();
    }

    // it stays exactly here from now on
    private void Freeze()
    {
        settled = true;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Static;
        }

        if (colliders != null)
        {
            foreach (Collider2D c in colliders)
            {
                if (c != null)
                    c.enabled = false;
            }
        }

        enabled = false;
    }

// after its death animation the body stays for a moment, fades and is gone
    private System.Collections.IEnumerator Vanish()
    {
        yield return new WaitForSeconds(Lifetime - FadeTime);

        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>(true);
        float t = 0f;

        while (t < FadeTime)
        {
            t += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(t / FadeTime);

            foreach (SpriteRenderer s in sprites)
            {
                if (s == null)
                    continue;

                Color c = s.color;
                c.a = a;
                s.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

}
