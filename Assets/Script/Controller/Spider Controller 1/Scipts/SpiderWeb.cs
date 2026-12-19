using UnityEngine;

public class SpiderWeb : MonoBehaviour
{
    [Header("Web Movement")]
    [SerializeField] private float speed = 7f;

    [SerializeField] private float lifetime = 3f;

    private Vector2 direction;
    private int damage;

    private bool initialized;


    // =========================================================
    // INITIALIZE
    // =========================================================

    public void Initialize(
        Vector2 directionToPlayer,
        int webDamage)
    {
        direction =
            directionToPlayer.normalized;

        damage =
            webDamage;

        initialized = true;


        // Rotate web toward target
        float angle =
            Mathf.Atan2(
                direction.y,
                direction.x
            ) * Mathf.Rad2Deg;


        transform.rotation =
            Quaternion.Euler(
                0f,
                0f,
                angle
            );
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!initialized)
            return;


        // Move the web
        transform.position +=
            (Vector3)(
                direction *
                speed *
                Time.deltaTime
            );


        // Destroy after lifetime
        lifetime -=
            Time.deltaTime;


        if (lifetime <= 0f)
        {
            Destroy(gameObject);
        }
    }


    // =========================================================
    // HIT PLAYER
    // =========================================================

    private void OnTriggerEnter2D(
        Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;


        // Send damage to whatever player health
        // script already exists.
        other.gameObject.SendMessage(
            "TakeDamage",
            damage,
            SendMessageOptions.DontRequireReceiver
        );


        Destroy(gameObject);
    }
}