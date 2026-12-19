using UnityEngine;
using UnityEngine.UI;

public class SpiderHealthBar : MonoBehaviour
{
    // =========================================================
    // HEALTH BAR
    // =========================================================

    [Header("Health Bar")]
    public Slider healthSlider;


    // =========================================================
    // SPIDER
    // =========================================================

    [Header("Spider")]
    public SpiderHealth spiderHealth;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        // Automatically find SpiderHealth from parent
        if (spiderHealth == null)
        {
            spiderHealth =
                GetComponentInParent<SpiderHealth>();
        }


        // Automatically find Slider
        if (healthSlider == null)
        {
            healthSlider =
                GetComponentInChildren<Slider>();
        }


        if (spiderHealth == null)
        {
            Debug.LogError(
                "SpiderHealthBar: SpiderHealth not found!"
            );

            return;
        }


        if (healthSlider == null)
        {
            Debug.LogError(
                "SpiderHealthBar: Slider not found!"
            );

            return;
        }


        // =====================================================
        // INITIAL HEALTH
        // =====================================================

        healthSlider.maxValue =
            spiderHealth.MaxHealth;

        healthSlider.value =
            spiderHealth.CurrentHealth;


        Debug.Log(
            "SPIDER HEALTH BAR STARTED: "
            + spiderHealth.CurrentHealth
            + "/"
            + spiderHealth.MaxHealth
        );
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (spiderHealth == null ||
            healthSlider == null)
        {
            return;
        }


        // Update maximum health
        healthSlider.maxValue =
            spiderHealth.MaxHealth;


        // Update current health
        healthSlider.value =
            spiderHealth.CurrentHealth;
    }
}