using UnityEngine;

public class TrapDamage : MonoBehaviour
{
    [Header("Trap Damage")]
    [SerializeField] private int damage = 5;

    [Header("Damage Interval")]
    [SerializeField] private float damageInterval = 0.5f;

    private PlayerHealth playerHealth;
    private float damageTimer;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth health =
            other.GetComponent<PlayerHealth>();

        if (health == null)
        {
            health =
                other.GetComponentInParent<PlayerHealth>();
        }

        if (health == null)
            return;

        playerHealth = health;

        // Damage immediately when touching the trap
        playerHealth.TakeDamage(damage);

        Debug.Log(
            "TRAP HIT! DAMAGE = "
            + damage
            + " | NEXT DAMAGE IN "
            + damageInterval
            + " SECONDS"
        );

        damageTimer = damageInterval;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (playerHealth == null)
            return;

        damageTimer -= Time.deltaTime;

        if (damageTimer <= 0f)
        {
            playerHealth.TakeDamage(damage);

            Debug.Log(
                "TRAP CONTINUOUS DAMAGE! DAMAGE = "
                + damage
            );

            damageTimer = damageInterval;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerHealth health =
            other.GetComponent<PlayerHealth>();

        if (health == null)
        {
            health =
                other.GetComponentInParent<PlayerHealth>();
        }

        if (health == playerHealth)
        {
            playerHealth = null;
            damageTimer = 0f;

            Debug.Log("WARRIOR LEFT TRAP!");
        }
    }
}