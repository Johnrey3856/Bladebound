using UnityEngine;

public class HealthPotion : MonoBehaviour
{
    [Header("Healing")]
    public int healAmount = 25;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth =
            other.GetComponent<PlayerHealth>();

        if (playerHealth == null)
        {
            return;
        }

        // Do nothing if health is already full
        if (playerHealth.CurrentHealth >= playerHealth.maxHealth)
        {
            Debug.Log("HEALTH IS FULL!");
            return;
        }

        // Heal the player
        playerHealth.Heal(healAmount);

        // Play heal sound
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayHeal();
            Debug.Log("HEAL SOUND TRIGGERED!");
        }
        else
        {
            Debug.LogWarning(
                "SoundManager.Instance is NULL!"
            );
        }

        // Destroy potion
        Destroy(gameObject);
    }
}