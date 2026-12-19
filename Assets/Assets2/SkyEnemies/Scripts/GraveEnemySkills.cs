using System.Collections;
using UnityEngine;

// =============================================================
// GRAVE KNIGHT  - Sword Slash (two-swing combo), Heavy Cleave (shockwave), Guard (-70% damage)
// COFFIN MIMIC  - sleeps as a plain coffin, wakes when you come near, then
//                 Lunge, Coffin Slam (shockwave) and Bone Spray
// =============================================================

public partial class GraveEnemyAI
{
    [Header("Skill damage")]
    public float thrustDamage = 15f;
    public float auraDamage = 16f;
    public float minionDamage = 9f;
    public float soulDamage = 7f;
    public float biteDamage = 14f;
    public float shadowDamage = 17f;
    public float chainDamage = 15f;
    public float eruptionDamage = 18f;
    public float swordDamage = 12f;
    public float shieldThrowDamage = 10f;

    [Header("Effect pictures (set by the prefab)")]
    public Sprite fxThrust;
    public Sprite fxSummon;
    public Sprite fxMinion;
    public Sprite fxAura;
    public Sprite fxDeathBoom;
    public Sprite fxSoul;
    public Sprite fxLungeTrail;
    public Sprite fxShadowTrail;
    public Sprite fxBiteFx;
    public Sprite fxTeleport;
    public Sprite fxSpiritBurst;
    public Sprite[] swordFrames;
    public Sprite[] shieldFrames;
    public Sprite[] soulVariants;
    public Sprite fxTrail;
    public Sprite fxLidOpen;
    public Sprite fxMouthGlow;
    public Sprite fxHitSpark;
    public Sprite fxExplosion;
    public Sprite fxDebris;
    public Sprite fxPoofVanish;
    public Sprite fxGhostTrail;
    public Sprite fxSlashEffect;
    public Sprite fxSoulCluster;

    private bool runAnim;

    // ---------------------------------------------------------
    // choosing what to do
    // ---------------------------------------------------------
    private void ChooseGroundAttack(float dx)
    {
        if (kind == Kind.Jaguar || kind == Kind.Guardian) { ChooseTempleAttack(dx); return; }

        if (kind == Kind.Crawler) { ChooseBogAttack(dx); return; }

        if (kind == Kind.Turtle || kind == Kind.Serpent) { ChooseLavaAttack(dx); return; }

        float r = Random.value;

        if (kind == Kind.Knight)
        {
            if (dx > 4.2f)
                return;

            if (r < 0.42f) StartCoroutine(SwordSlash());
            else if (r < 0.78f) StartCoroutine(GroundSlam());
            else StartCoroutine(ShieldBarrier());
        }
        else
        {
            if (dx > 10f)
                return;

            if (dx <= 3.5f)
            {
                if (r < 0.50f) StartCoroutine(CoffinSlam());
                else StartCoroutine(BoneBurst());
            }
            else if (dx <= 7f)
            {
                if (r < 0.40f) StartCoroutine(Lunge());
                else if (r < 0.65f) StartCoroutine(CoffinSlam());
                else StartCoroutine(BoneBurst());
            }
            else
            {
                if (r < 0.60f) StartCoroutine(Lunge());
                else StartCoroutine(BoneBurst());
            }
        }
    }

    // ---------------------------------------------------------
    // GRAVE KNIGHT
    // ---------------------------------------------------------

    // two swings: wind-up, swing, recover, swing, recover
    private IEnumerator SwordSlash()
    {
        BeginAttack("gk_Slash");
        Show("Slash Glow", fxFire, transform.position + new Vector3(facing * 0.9f, 2.0f, 0f), new Vector2(facing * 1.5f, 1.9f), 0.28f, 7);
        yield return new WaitForSeconds(0.28f);

        if (!dead)
        {
            DamageBox(new Vector2(2.0f, 0.4f) * bigScale, new Vector2(3.8f, 3.2f) * bigScale, slashDamage);
            Show("Slash Fx", fxSlash, transform.position + new Vector3(facing * 2.1f, 1.5f, 0f), new Vector2(facing * 3.4f, 3.0f), 0.22f, 8);
        }

        yield return new WaitForSeconds(0.38f);

        if (!dead)
        {
            DamageBox(new Vector2(2.0f, 0.4f) * bigScale, new Vector2(4.0f, 3.2f) * bigScale, slashDamage);
            Show("Slash Fx", fxSlash, transform.position + new Vector3(facing * 2.3f, 1.7f, 0f), new Vector2(facing * 3.8f, 3.4f), 0.25f, 8);
            Show("Slash Dust", fxTrail, transform.position + new Vector3(facing * 0.6f, 0.4f, 0f), new Vector2(facing * 3.0f, 1.0f), 0.4f, 6);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("gk_Slash") - 0.66f) + 0.1f);
        EndAttack(0f);
    }

    // sword raised overhead and held, then the cleave comes down with a shockwave
    private IEnumerator GroundSlam()
    {
        BeginAttack("gk_Heavy");
        Show("Heavy Glow", fxFire, transform.position + new Vector3(facing * 0.6f, 3.3f, 0f), new Vector2(facing * 1.8f, 2.2f), 0.5f, 7);
        yield return new WaitForSeconds(0.64f);

        if (!dead)
        {
            float gy = FeetY();
            Vector3 at = transform.position + new Vector3(facing * 2.6f, 0f, 0f);

            Show("Cleave Arc", fxHeavy, transform.position + new Vector3(facing * 1.9f, 1.9f, 0f), new Vector2(facing * 4.2f, 4.2f), 0.3f, 8);
            Show("Slam Wave", fxShock, new Vector3(at.x, gy + 0.9f, 0f), new Vector2(7.5f, 3.0f), 0.45f, 6);
            Show("Slam Impact", fxImpact, new Vector3(at.x, gy + 1.2f, 0f), new Vector2(4.2f, 2.8f), 0.4f, 7);
            Show("Slam Burst", fxBurst, new Vector3(at.x, gy + 1.0f, 0f), new Vector2(2.6f, 2.6f), 0.5f, 7);
            DamageBox(new Vector2(2.6f, 1.0f) * bigScale, new Vector2(5.2f, 3.6f) * bigScale, heavyDamage);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("gk_Heavy") - 0.64f) + 0.25f);
        EndAttack(0.5f);
    }

    // shield up, takes much less damage while it is raised
    private IEnumerator ShieldBarrier()
    {
        BeginAttack("gk_Guard");
        guarding = true;
        Show("Guard Shield", fxGuard, transform.position + new Vector3(facing * 1.2f, 1.7f, 0f), new Vector2(facing * 2.8f, 2.8f), 1.5f, 7);

        yield return new WaitForSeconds(1.6f);

        EndAttack(-0.2f);
    }

    // ---------------------------------------------------------
    // COFFIN MIMIC
    // ---------------------------------------------------------
    private IEnumerator WakeUp()
    {
        busy = true;
        awake = true;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        PlayState("cm_Wake");

        Show("Reveal Flame", fxLidOpen, transform.position + new Vector3(0f, 1.9f, 0f), new Vector2(3.0f, 3.2f), 0.6f, 8);
        Show("Reveal Dust", fxDust, transform.position + new Vector3(0f, 0.5f, 0f), new Vector2(4.0f, 1.6f), 0.5f, 6);

        yield return new WaitForSeconds(ClipLength("cm_Wake") + 0.1f);

        busy = false;
        cooldown = 0.6f;
        PlayState("cm_Idle");
    }

    // the coffin tilts, leaps at the warrior and slams down with a shockwave
    private IEnumerator CoffinSlam()
    {
        BeginAttack("cm_Slam");
        yield return new WaitForSeconds(0.14f);

        if (dead)
            yield break;

        facing = PlayerCenter().x > transform.position.x ? 1 : -1;
        body.linearVelocity = new Vector2(facing * 4.5f, 7.5f);

        yield return new WaitForSeconds(0.50f);

        if (dead)
            yield break;

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        float gy = FeetY();
        Show("Slam Shock", fxSlam, new Vector3(transform.position.x, gy + 0.6f, 0f), new Vector2(8.0f, 2.4f), 0.5f, 7);
        Show("Slam Dust L", fxDust, new Vector3(transform.position.x - 1.6f, gy + 0.5f, 0f), new Vector2(-2.6f, 1.8f), 0.5f, 6);
        Show("Slam Dust R", fxDust, new Vector3(transform.position.x + 1.6f, gy + 0.5f, 0f), new Vector2(2.6f, 1.8f), 0.5f, 6);
        DamageBox(new Vector2(0f, 0.6f) * bigScale, new Vector2(6.0f, 2.6f) * bigScale, slamDamage);

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("cm_Slam") - 0.64f) + 0.1f);
        EndAttack(0.3f);
    }

    // the lid flies open and a spray of bones shoots out toward the warrior
    private IEnumerator BoneBurst()
    {
        BeginAttack("cm_Burst");
        Show("Burst Glow", fxMouthGlow, transform.position + new Vector3(0f, 1.5f, 0f), new Vector2(2.4f, 2.4f), 0.4f, 8);
        yield return new WaitForSeconds(0.38f);

        if (!dead)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 1.6f);
            Vector2 aim = AimFrom(from);
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float[] spread = { -36f, -24f, -12f, 0f, 12f, 24f, 36f };

            for (int i = 0; i < spread.Length; i++)
            {
                float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
                FireProjectile(fxBone, from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 9f, boneDamage, 1.5f, 0f, 0f);
            }

            Show("Burst Ghost", fxGhostTrail, transform.position + new Vector3(0f, 1.7f, 0f), new Vector2(3.4f, 2.0f), 0.5f, 8);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("cm_Burst") - 0.38f) + 0.1f);
        EndAttack(0.3f);
    }

    private IEnumerator Lunge()
    {
        BeginAttack("cm_Lunge");
        yield return new WaitForSeconds(0.20f);

        if (dead)
            yield break;

        Vector2 dir = new Vector2(Mathf.Sign(PlayerCenter().x - transform.position.x), 0f);
        facing = (int)dir.x;
        bool hit = false;
        float t = 0f;

        Show("Lunge Trail", fxLungeTrail, transform.position + new Vector3(-facing * 2.2f, 1.2f, 0f), new Vector2(facing * 4.6f, 1.6f), 0.4f, 6);
        Show("Lunge Dust", fxDust, transform.position + new Vector3(-facing * 1.4f, 0.8f, 0f), new Vector2(facing * 3.0f, 2.0f), 0.5f, 6);

        while (t < 0.42f && !dead)
        {
            if (!GroundAhead(1.4f))
                break;

            body.linearVelocity = new Vector2(dir.x * 13f, body.linearVelocity.y);

            if (!hit && DamageBox(new Vector2(1.2f, 0.9f) * bigScale, new Vector2(3.0f, 2.4f) * bigScale, lungeDamage))
                hit = true;

            t += Time.deltaTime;
            yield return null;
        }

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

        float rest = ClipLength("cm_Lunge") - 0.20f - t;

        if (rest > 0f)
            yield return new WaitForSeconds(rest);

        EndAttack(0.3f);
    }

    private void SetHidden(bool hidden)
    {
        if (sprite != null)
            sprite.enabled = !hidden;

        if (bodyCol != null)
            bodyCol.enabled = !hidden;

        if (body != null)
        {
            body.simulated = !hidden;

            if (hidden)
                body.linearVelocity = Vector2.zero;
        }
    }

    // a spirit rises out of the broken coffin
    private IEnumerator MimicDeathFx()
    {
        yield return new WaitForSeconds(0.5f);
        Show("Mimic Spirit", fxDeathBoom, transform.position + new Vector3(0f, 1.8f, 0f), new Vector2(2.6f, 3.2f), 1.0f, 8);
    }
}
