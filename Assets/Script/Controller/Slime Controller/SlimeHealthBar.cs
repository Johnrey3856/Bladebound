using UnityEngine;
using UnityEngine.UI;

public class SlimeHealthBar : MonoBehaviour
{
    [Header("Health Bar")]
    public Slider healthSlider;

    [Header("Enemy")]
    public SlimeHealth slimeHealth;

    private void Start()
    {
        // Automatically find SlimeHealth
        // from the parent enemy
        if (slimeHealth == null)
        {
            slimeHealth = GetComponentInParent<SlimeHealth>();
        }

        // Automatically find Slider
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
        }

        if (slimeHealth == null)
        {
            Debug.LogError(
                "EnemyHealthBar: SlimeHealth not found!"
            );

            return;
        }

        if (healthSlider == null)
        {
            Debug.LogError(
                "EnemyHealthBar: Slider not found!"
            );

            return;
        }

        // Set starting health
        healthSlider.maxValue = slimeHealth.maxHealth;
        healthSlider.value = slimeHealth.CurrentHealth;
    }

    private void Update()
    {
        if (slimeHealth == null)
            return;

        if (healthSlider == null)
            return;

        // Update health bar
        healthSlider.maxValue = slimeHealth.maxHealth;
        healthSlider.value = slimeHealth.CurrentHealth;
    }
}