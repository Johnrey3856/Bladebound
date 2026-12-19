using UnityEngine;

public class FrostWitchAnimationEvents : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FrostWitchAI witchAI;
    [SerializeField] private Transform attackPoint;

    [Header("Attack Prefabs")]
    [SerializeField] private GameObject frostWitchIceBoltPrefab;
    [SerializeField] private GameObject frostWitchFrostTrapPrefab;

    [Header("Frost Nova")]
    [SerializeField] private GameObject frostNovaHitbox;

    private void Awake()
    {
        if (witchAI == null)
            witchAI = GetComponentInParent<FrostWitchAI>();

        if (attackPoint == null && witchAI != null)
        {
            attackPoint =
                witchAI.transform.Find("AttackPoint");
        }

        if (frostNovaHitbox == null && witchAI != null)
        {
            frostNovaHitbox =
                witchAI.transform
                .Find("FrostNovaHitbox")
                ?.gameObject;
        }

        if (frostNovaHitbox != null)
            frostNovaHitbox.SetActive(false);
    }

    // =========================================================
    // ICE BOLT
    // =========================================================

    public void SpawnIceBolt()
    {
        Debug.Log(
            "[Frost Witch Event] SpawnIceBolt fired."
        );

        if (witchAI == null)
        {
            Debug.LogError(
                "[Frost Witch Event] FrostWitchAI missing."
            );
            return;
        }

        if (frostWitchIceBoltPrefab == null)
        {
            Debug.LogError(
                "[Frost Witch Event] Ice Bolt prefab missing."
            );
            return;
        }

        if (attackPoint == null)
        {
            Debug.LogError(
                "[Frost Witch Event] AttackPoint missing."
            );
            return;
        }

        GameObject bolt =
            Instantiate(
                frostWitchIceBoltPrefab,
                attackPoint.position,
                Quaternion.identity
            );

        witchAI.InitializeIceBolt(bolt);
    }

    // =========================================================
    // FROST TRAP
    // =========================================================

    public void SpawnFrostTrap()
    {
        Debug.Log(
            "[Frost Witch Event] SpawnFrostTrap fired."
        );

        if (witchAI == null)
            return;

        if (frostWitchFrostTrapPrefab == null)
        {
            Debug.LogError(
                "[Frost Witch Event] Frost Trap prefab missing."
            );
            return;
        }

        Vector3 spawnPosition =
            witchAI.GetPlayerPosition();

        GameObject trap =
            Instantiate(
                frostWitchFrostTrapPrefab,
                spawnPosition,
                Quaternion.identity
            );

        FrostWitchTrap trapScript =
            trap.GetComponent<FrostWitchTrap>();

        if (trapScript != null)
        {
            trapScript.SetDamage(
                witchAI.GetFrostTrapDamage()
            );
        }
    }

    // =========================================================
    // ICE LANCE
    // =========================================================

    public void ActivateIceLance()
    {
        Debug.Log(
            "[Frost Witch Event] ActivateIceLance fired."
        );

        if (witchAI != null)
            witchAI.ActivateIceLance();
    }

    // =========================================================
    // FROST NOVA
    // =========================================================

    public void ActivateFrostNova()
    {
        Debug.Log("[Frost Witch Event] ActivateFrostNova fired.");

        if (frostNovaHitbox == null)
        {
            Debug.LogError(
                "[Frost Witch Event] FrostNovaHitbox missing."
            );

            return;
        }

        frostNovaHitbox.SetActive(true);

        FrostWitchHitbox hitbox =
            frostNovaHitbox.GetComponent<FrostWitchHitbox>();

        if (hitbox != null)
        {
            hitbox.ActivateNovaHit();
        }
        else
        {
            Debug.LogError(
                "[Frost Witch Event] " +
                "FrostNovaHitbox has no FrostWitchHitbox."
            );
        }
    }

    public void DeactivateFrostNova()
    {
        Debug.Log(
            "[Frost Witch Event] DeactivateFrostNova fired."
        );

        if (frostNovaHitbox != null)
            frostNovaHitbox.SetActive(false);
    }

    // =========================================================
    // END OF SPELL
    // =========================================================

    public void EndAttack()
    {
        Debug.Log(
            "[Frost Witch Event] Attack animation finished."
        );

        if (witchAI != null)
            witchAI.EndAttack();
    }

    public void EndHurt()
    {
        if (witchAI == null)
        {
            Debug.LogError(
                "[Frost Witch Event] " +
                "FrostWitchAI reference missing."
            );

            return;
        }

        Debug.Log(
            "[Frost Witch Event] EndHurt fired."
        );

        witchAI.EndHurt();
    }

}