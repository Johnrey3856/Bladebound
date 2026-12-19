using UnityEngine;
using UnityEngine.UI;

public class HealthBarScript : MonoBehaviour
{
    [Header("UI")]
    public Slider healthBarSlider;

    [Header("Player")]
    public PlayerHealth playerHealth;

    private void Start()
    {
        if (playerHealth == null)
        {
            Debug.LogError(
                "HealthBar: PlayerHealth is not assigned!"
            );
            return;
        }

        healthBarSlider.maxValue = playerHealth.maxHealth;
        healthBarSlider.value = playerHealth.CurrentHealth;
    }

    private void Update()
    {
        if (playerHealth == null)
            return;

        healthBarSlider.maxValue = playerHealth.maxHealth;
        healthBarSlider.value = playerHealth.CurrentHealth;
    }
}