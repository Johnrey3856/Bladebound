using UnityEngine;

// =============================================================
// CONVEYOR PLATFORM
//
// A moving belt. Anyone standing on it is carried along:
//   direction = 1   to the right (with you: a speed boost)
//   direction = -1  to the left  (against you: you have to push)
// You can still run, jump and dash on it as normal; the belt just
// adds its own movement.
// =============================================================

public class ConveyorPlatform : MonoBehaviour
{
    public int direction = 1;
    public float speed = 4.5f;

    private Collider2D[] solids;

    private void Awake()
    {
        solids = GetComponents<Collider2D>();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        Rigidbody2D body = collision.rigidbody;

        if (body == null)
            return;

        // only when standing on TOP of the belt
        float top = float.MinValue;

        foreach (Collider2D c in solids)
        {
            if (c != null && !c.isTrigger)
                top = Mathf.Max(top, c.bounds.max.y);
        }

        if (collision.collider.bounds.min.y < top - 0.35f)
            return;

        body.position += Vector2.right * direction * speed * Time.fixedDeltaTime;
    }
}
