using UnityEngine;
using UnityEngine.UI;

public class GhostHealthBar : MonoBehaviour
{
    [Header("Health Bar")]
    public Slider healthSlider;

    [Header("Ghost")]
    public GhostHealth ghostHealth;

    private void Start()
    {
        // Automatically find GhostHealth from the parent
        if (ghostHealth == null)
        {
            ghostHealth = GetComponentInParent<GhostHealth>();
        }

        // Automatically find the Slider
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
        }

        if (ghostHealth == null)
        {
            Debug.LogError("GhostHealthBar: GhostHealth not found!");
            return;
        }

        if (healthSlider == null)
        {
            Debug.LogError("GhostHealthBar: Slider not found!");
            return;
        }

        // Set the initial health
        healthSlider.maxValue = ghostHealth.maxHealth;
        healthSlider.value = ghostHealth.CurrentHealth;
    }

    private void Update()
    {
        if (ghostHealth == null || healthSlider == null)
            return;

        // Update the health bar
        healthSlider.maxValue = ghostHealth.maxHealth;
        healthSlider.value = ghostHealth.CurrentHealth;
    }
}