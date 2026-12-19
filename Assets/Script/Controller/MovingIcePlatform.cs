using System.Collections.Generic;
using UnityEngine;

// =============================================================
// MOVING ICE PLATFORM
//
// Glides back and forth between where it is placed and "travel"
// away from there. Anything standing on it (the player) is carried
// along, so you can ride it across a chasm or up a cliff.
//
//   travel         how far it moves from its start (x, y)
//   speed          units per second
//   pauseAtEnds    seconds it waits at each end
//   startDelay     wait before the first move (to stagger platforms)
// =============================================================

[RequireComponent(typeof(Rigidbody2D))]
public class MovingIcePlatform : MonoBehaviour
{
    [Tooltip("How far the platform travels from where it is placed (it goes there and back).")]
    public Vector2 travel = new Vector2(8f, 0f);

    public float speed = 3f;
    public float pauseAtEnds = 0.5f;
    public float startDelay = 0f;

    private Rigidbody2D body;
    private Collider2D[] solids;

    private Vector2 pointA;
    private Vector2 pointB;
    private bool goingToB = true;
    private float pauseTimer;

    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.useFullKinematicContacts = true;

        solids = GetComponents<Collider2D>();

        pointA = body.position;
        pointB = pointA + travel;

        pauseTimer = startDelay;
    }

    private void FixedUpdate()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector2 target = goingToB ? pointB : pointA;
        Vector2 next = Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
        Vector2 delta = next - body.position;

        body.MovePosition(next);

        // carry whoever is standing on the platform
        riders.RemoveWhere(r => r == null);

        foreach (Rigidbody2D rider in riders)
            rider.position += delta;

        if ((next - target).sqrMagnitude < 0.0001f)
        {
            goingToB = !goingToB;
            pauseTimer = pauseAtEnds;
        }
    }

    // A rider is something that touches the TOP of the platform
    private bool IsOnTop(Collision2D collision)
    {
        if (solids == null || solids.Length == 0)
            return false;

        float top = float.MinValue;

        foreach (Collider2D c in solids)
        {
            if (c != null && !c.isTrigger)
                top = Mathf.Max(top, c.bounds.max.y);
        }

        return collision.collider.bounds.min.y >= top - 0.35f;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        Rigidbody2D other = collision.rigidbody;

        if (other == null || !collision.gameObject.CompareTag("Player"))
            return;

        if (IsOnTop(collision))
            riders.Add(other);
        else
            riders.Remove(other);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null)
            riders.Remove(collision.rigidbody);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? (Vector3)pointA : transform.position;
        Vector3 b = a + (Vector3)travel;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(a, 0.3f);
        Gizmos.DrawWireSphere(b, 0.3f);
    }
}
