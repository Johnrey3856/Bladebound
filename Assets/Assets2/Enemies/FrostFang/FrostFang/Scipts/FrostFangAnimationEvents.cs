using UnityEngine;

public class FrostFangAnimationEvents : MonoBehaviour
{
    private FrostFangAI boss;


    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        boss =
            GetComponentInParent<FrostFangAI>();

        if (boss == null)
        {
            Debug.LogError(
                "[FrostFangAnimationEvents] "
                + "Could not find FrostFangAI in parent."
            );
        }
    }


    // ============================================================
    // HEAVY SMASH
    // ============================================================

    public void Animation_SmashImpact()
    {
        if (boss != null)
            boss.Animation_SmashImpact();
    }


    // ============================================================
    // BOULDER
    // ============================================================

    public void Animation_SpawnBoulder()
    {
        if (boss != null)
            boss.Animation_SpawnBoulder();
    }


    // ============================================================
    // SHOCKWAVE
    // ============================================================

    public void Animation_SpawnShockwave()
    {
        if (boss != null)
            boss.Animation_SpawnShockwave();
    }


    // ============================================================
    // ICE RAIN
    // ============================================================

    public void Animation_StartIceRain()
    {
        if (boss != null)
            boss.Animation_StartIceRain();
    }


    // ============================================================
    // ICE SHARDS
    // ============================================================

    public void Animation_SpawnIceShards()
    {
        if (boss != null)
            boss.Animation_SpawnIceShards();
    }


    // ============================================================
    // CHARGE START
    // ============================================================

    public void Animation_StartCharge()
    {
        if (boss != null)
            boss.Animation_StartCharge();
    }


    // ============================================================
    // CHARGE END
    // ============================================================

    public void Animation_EndCharge()
    {
        if (boss != null)
            boss.Animation_EndCharge();
    }
}