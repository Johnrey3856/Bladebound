using UnityEngine;

// =============================================================
// TELEPORTER  (the blue portal door)
//
// Walk into it and you appear at its partner door. Put one at the
// start of a hard stretch and one at the end, and it becomes a
// shortcut. A short pause stops you bouncing straight back.
// =============================================================

public class Teleporter : MonoBehaviour
{
    [Tooltip("The partner door: you appear here.")]
    public Transform destination;

    [Tooltip("How far above the partner door's base the player appears.")]
    public Vector2 arrivalOffset = new Vector2(0f, 1.2f);

    private static float blockedUntil;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (destination == null || !other.CompareTag("Player"))
            return;

        if (Time.time < blockedUntil)
            return;

        blockedUntil = Time.time + 1.5f;

        Transform player = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        player.position = destination.position + (Vector3)arrivalOffset;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();

        if (body != null)
            body.linearVelocity = Vector2.zero;
    }
}
