using UnityEngine;

public class FrostWolfAnimationEvents : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FrostWolfAI frostWolfAI;

    // ============================================================
    // BITE
    // ============================================================

    public void EnableBiteHitbox()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.EnableBiteHitbox();

        // Damage happens at the exact same animation frame.
        frostWolfAI.PerformBiteHit();
    }

    public void DisableBiteHitbox()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.DisableBiteHitbox();
    }

    // ============================================================
    // POUNCE
    // ============================================================

    public void StartPounce()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.StartPounceMovement();
    }

    public void EnablePounceHitbox()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.EnablePounceHitbox();

        // Damage happens at the impact frame.
        frostWolfAI.PerformPounceHit();
    }

    public void DisablePounceHitbox()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.DisablePounceHitbox();
    }

    public void StopPounce()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.StopPounceMovement();
    }

    // ============================================================
    // HOWL
    // ============================================================

    public void PerformHowlBlast()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.PerformHowlBlast();
    }

    // ============================================================
    // ATTACK FINISH
    // ============================================================

    public void FinishAttack()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.FinishAttack();
    }

    // ============================================================
    // HURT
    // ============================================================

    public void FinishHurt()
    {
        if (frostWolfAI == null)
            return;

        frostWolfAI.FinishHurt();
    }
}