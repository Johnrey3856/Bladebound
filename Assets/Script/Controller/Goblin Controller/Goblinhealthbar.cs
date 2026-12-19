using UnityEngine;
using UnityEngine.UI;

public class GoblinHealthBar : MonoBehaviour
{
    [Header("Health Bar")]
    public Slider healthSlider;

    [Header("Goblin")]
    public GoblinHealth goblinHealth;

    private void Start()
    {
        // Automatically find GoblinHealth from the parent
        if (goblinHealth == null)
        {
            goblinHealth = GetComponentInParent<GoblinHealth>();
        }

        // Automatically find the Slider
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
        }

        if (goblinHealth == null)
        {
            Debug.LogError("GoblinHealthBar: GoblinHealth not found!");
            return;
        }

        if (healthSlider == null)
        {
            Debug.LogError("GoblinHealthBar: Slider not found!");
            return;
        }

        // Set initial health
        healthSlider.maxValue = goblinHealth.MaxHealth;
        healthSlider.value = goblinHealth.CurrentHealth;
    }

    private void Update()
    {
        if (goblinHealth == null || healthSlider == null)
            return;

        // Update health bar whenever Goblin takes damage
        healthSlider.maxValue = goblinHealth.MaxHealth;
        healthSlider.value = goblinHealth.CurrentHealth;
    }
}