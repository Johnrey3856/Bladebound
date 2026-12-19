using UnityEngine;
using UnityEngine.UI;

public class SkeletonHealthBar : MonoBehaviour
{
    [Header("Health Bar")]
    public Slider healthSlider;

    [Header("Skeleton")]
    public SkeletonHealth skeletonHealth;

    private void Start()
    {
        // Automatically find SkeletonHealth from the parent
        if (skeletonHealth == null)
        {
            skeletonHealth = GetComponentInParent<SkeletonHealth>();
        }

        // Automatically find Slider
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>();
        }

        if (skeletonHealth == null)
        {
            Debug.LogError("SkeletonHealthBar: SkeletonHealth not found!");
            return;
        }

        if (healthSlider == null)
        {
            Debug.LogError("SkeletonHealthBar: Slider not found!");
            return;
        }

        // Set health bar
        healthSlider.maxValue = skeletonHealth.maxHealth;
        healthSlider.value = skeletonHealth.CurrentHealth;
    }

    private void Update()
    {
        if (skeletonHealth == null)
            return;

        if (healthSlider == null)
            return;

        // Update health bar whenever Skeleton takes damage
        healthSlider.maxValue = skeletonHealth.maxHealth;
        healthSlider.value = skeletonHealth.CurrentHealth;
    }
}