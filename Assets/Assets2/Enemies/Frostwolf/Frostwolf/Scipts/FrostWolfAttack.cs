using UnityEngine;

public class FrostWolfAttack : MonoBehaviour
{
    [Header("Attack Hitboxes")]
    [SerializeField] private GameObject biteHitbox;
    [SerializeField] private GameObject pounceHitbox;

    private void Start()
    {
        DisableAttackHitboxes();

        // HowlHitbox stays active permanently
    }

    public void EnableBiteHitbox()
    {
        biteHitbox.SetActive(true);
    }

    public void DisableBiteHitbox()
    {
        biteHitbox.SetActive(false);
    }

    public void EnablePounceHitbox()
    {
        pounceHitbox.SetActive(true);
    }

    public void DisablePounceHitbox()
    {
        pounceHitbox.SetActive(false);
    }

    private void DisableAttackHitboxes()
    {
        biteHitbox.SetActive(false);
        pounceHitbox.SetActive(false);
    }
}