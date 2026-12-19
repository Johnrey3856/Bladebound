using UnityEngine;

// =============================================================
// ENEMY LEASH
//
// Keeps an enemy on its own platform. These enemies walk straight
// toward the player and do not look where they are going, so on a
// floating island they would simply walk off the edge. The leash
// holds them between two x positions.
// =============================================================

public class EnemyLeash : MonoBehaviour
{
    public float minX;
    public float maxX;

    private Rigidbody2D body;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        Vector3 p = transform.position;

        if (p.x >= minX && p.x <= maxX)
            return;

        p.x = Mathf.Clamp(p.x, minX, maxX);
        transform.position = p;

        if (body != null)
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }
}
