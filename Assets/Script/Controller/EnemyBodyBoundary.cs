using System.Reflection;
using UnityEngine;

// =============================================================
// ENEMY BODY BOUNDARY
//
// Gives an enemy a solid body with boundaries of its own:
//
//   - the warrior CANNOT walk through the enemy
//   - if the warrior pushes against it, the enemy is PUSHED BACK
//       (a heavy enemy gives way slowly, a light one more easily)
//   - the enemy cannot shove the WARRIOR around: when it walks into him
//       it simply stops at its own boundary
//   - the enemy is never pushed off the edge of a platform: the edge is
//       its boundary too (and an EnemyLeash still limits how far it roams)
//
// How: while the warrior is pressing against the enemy sideways, the enemy
// is held immovable for the physics engine and moved ONLY by this script, by
// exactly the amount allowed. That is what makes its weight and its edges
// reliable. As soon as he steps away, the enemy is a normal body again.
//
//   resistance   how much of the warrior's walking speed the enemy is pushed
//                back at. 0.5 = half his speed. Lower = heavier.
//
// EnemyBodyInstaller puts one on every living enemy in every scene, so no
// scene has to be edited by hand.
// =============================================================

[DefaultExecutionOrder(200)]   // runs after the enemy's own AI each physics step
public class EnemyBodyBoundary : MonoBehaviour
{
    public float resistance = 0.5f;

    private const float ContactMemory = 0.12f;

    private Rigidbody2D body;
    private bool held;
    private RigidbodyType2D heldType;
    private float contactUntil;
    private float contactDirection;      // +1: the enemy is on the warrior's right, -1: on his left
    private float contactInput;          // the warrior's walking input toward the enemy (0 when he is not pushing)
    private Collider2D contactCollider;  // the enemy's own collider that is being touched
    private float warriorSpeed = 10f;

    private static FieldInfo inputField;

    // puts a body boundary on the enemy (once)
    public static void Attach(GameObject enemy)
    {
        if (enemy == null || !enemy.activeInHierarchy)
            return;

        // a dead enemy (a corpse) is not in anyone's way
        if (enemy.GetComponent<EnemyCorpse>() != null)
            return;

        if (enemy.GetComponent<EnemyBodyBoundary>() != null)
            return;

        // it needs a rigidbody to be pushed
        if (enemy.GetComponent<Rigidbody2D>() == null)
            return;

        EnemyBodyBoundary boundary = enemy.AddComponent<EnemyBodyBoundary>();

        // the heavy ones give way slowly
        if (enemy.GetComponent<FrostFangAI>() != null || enemy.GetComponent<IgnivarAI>() != null)
            boundary.resistance = 0.12f;
        else if (enemy.GetComponent<CyberEnemyAI>() != null)
            boundary.resistance = CyberEnemyAI.BodyResistance(enemy);
        else if (enemy.GetComponent<CyberOverlordAI>() != null)
            boundary.resistance = CyberOverlordAI.BodyResistance(enemy);
        else if (enemy.GetComponent<MushroomEnemyAI>() != null)
            boundary.resistance = MushroomEnemyAI.BodyResistance(enemy);
        else if (enemy.GetComponent<ScarabBruteAI>() != null || enemy.GetComponent<VineStranglerAI>() != null)
            boundary.resistance = 0.25f;
        else
            boundary.resistance = 0.5f;
    }

    // Lets an enemy run THROUGH the warrior for a moment (a charge, a dash, a leap),
    // so a fast attack never shoves him across the screen. Call again with false to make it solid again.
    public static void PassThroughPlayer(GameObject enemy, bool pass)
    {
        if (enemy == null)
            return;

        GameObject warrior = GameObject.FindGameObjectWithTag("Player");

        if (warrior == null)
            return;

        Collider2D[] theirs = warrior.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D mine in enemy.GetComponentsInChildren<Collider2D>())
        {
            if (mine == null || mine.isTrigger)
                continue;

            foreach (Collider2D other in theirs)
            {
                if (other != null && !other.isTrigger)
                    Physics2D.IgnoreCollision(mine, other, pass);
            }
        }
    }

    private CyberOverlordAI overlord;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        overlord = GetComponent<CyberOverlordAI>();
    }

    // the warrior is touching the enemy: remember how
    private void OnCollisionEnter2D(Collision2D collision)
    {
        Note(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        Note(collision);
    }

    private void Note(Collision2D collision)
    {
        if (body == null || collision.collider == null)
            return;

        PlayerController warrior = collision.collider.GetComponentInParent<PlayerController>();

        if (warrior == null)
            return;

        Collider2D mine = collision.otherCollider;
        Collider2D his = collision.collider;

        if (mine == null)
            return;

        // only a SIDEWAYS meeting counts (standing on its head, or under it, does not)
        bool onTop = his.bounds.min.y >= mine.bounds.max.y - 0.25f;
        bool below = mine.bounds.min.y >= his.bounds.max.y - 0.25f;

        if (onTop || below)
            return;

        contactDirection = mine.bounds.center.x >= his.bounds.center.x ? 1f : -1f;
        contactCollider = mine;
        warriorSpeed = warrior.moveSpeed;
        contactInput = ReadInput(warrior) * contactDirection;
        contactUntil = Time.time + ContactMemory;
    }

    private void FixedUpdate()
    {
        if (body == null)
            return;

        // a dead boss is frozen by its own death code. Handing the body back to the physics engine here
        // (Release) made the wreck fall through the floor when the warrior was touching it as it died.
        if (overlord != null && overlord.IsDead())
        {
            held = false;
            enabled = false;
            return;
        }

        bool touching = Time.time < contactUntil;

        if (!touching)
        {
            Release();
            return;
        }

        // an enemy that is falling or leaping is left to the physics engine
        bool settled = body.gravityScale <= 0.01f || Mathf.Abs(body.linearVelocity.y) < 0.6f;

        if (!settled)
        {
            Release();
            return;
        }

        Hold();

        // the enemy never walks into the warrior: it stops at its own boundary
        Vector2 velocity = body.linearVelocity;

        

        // (held enemies do not fall or slide: only this script moves them sideways)
        body.linearVelocity = new Vector2(velocity.x, body.gravityScale <= 0.01f ? velocity.y : 0f);

        // the warrior pushes it back
        if (contactInput > 0.1f && contactCollider != null && SolidGroundAhead(contactCollider, contactDirection))
        {
            float speed = warriorSpeed * Mathf.Clamp01(resistance);
            body.position += new Vector2(contactDirection * speed * Time.fixedDeltaTime, 0f);
        }
    }

    // immovable for the physics engine: only this script moves it
    private void Hold()
    {
        if (held)
            return;

        held = true;
        heldType = body.bodyType;
        body.bodyType = RigidbodyType2D.Kinematic;
    }

    // a normal body again
    private void Release()
    {
        if (!held)
            return;

        held = false;
        body.bodyType = heldType;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private void OnDisable()
    {
        Release();
    }

    private void OnDestroy()
    {
        Release();
    }

    // is the warrior pressing toward the enemy? (his own walking input)
    private static float ReadInput(PlayerController warrior)
    {
        if (inputField == null)
            inputField = typeof(PlayerController).GetField("horizontalInput", BindingFlags.NonPublic | BindingFlags.Instance);

        if (inputField == null)
            return 0f;

        return (float)inputField.GetValue(warrior);
    }

    // the edge of a platform is a boundary: an enemy that walks on the ground is never pushed off it
    private bool SolidGroundAhead(Collider2D mine, float direction)
    {
        // flying enemies have no ground to fall from
        if (body.gravityScale <= 0.01f)
            return true;

        Bounds b = mine.bounds;
        Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + 0.45f), b.min.y + 0.3f);

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 1.4f))
        {
            Collider2D c = hit.collider;

            if (c == null || c.isTrigger || c.transform.IsChildOf(transform))
                continue;

            if (c.CompareTag("Player") || c.CompareTag("Enemy") || c.GetComponentInParent<PlayerController>() != null)
                continue;

            if (c.GetComponentInParent<EnemyCorpse>() != null || c.gameObject.layer == LayerMask.NameToLayer("Enemy"))
                continue;

            return true;
        }

        return false;
    }
}
