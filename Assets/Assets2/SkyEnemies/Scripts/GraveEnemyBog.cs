using System.Collections;
using UnityEngine;

// =============================================================
// BOG CRAWLER  (Level 6, the swamp)
//
//   Claw Combo     two fast swipes with green slashes
//   Bog Lunge      crouches, then throws itself across the gap, leaving a vine trail
//   Mud Dive       sinks into the swamp, tunnels under the ground toward you, leaves a
//                  mound as a warning, then bursts out underneath you
//   Toxic Spit     roars and spits three poison globs in a fan
//                  (below half health it also becomes faster and more aggressive)
// =============================================================

public partial class GraveEnemyAI
{
    [Header("Bog Crawler - damage")]
    public float bogClawDamage = 10f;
    public float bogLungeDamage = 15f;
    public float bogBurstDamage = 16f;
    public float bogSpitDamage = 9f;

    [Header("Bog Crawler - pictures (set by the prefab)")]
    public Sprite bClaw1;
    public Sprite bClaw2;
    public Sprite bVineSpikes;
    public Sprite bVineGrab;
    public Sprite bTrail;
    public Sprite bDust;
    public Sprite bWhip;
    public Sprite bSnare;
    public Sprite bSlime;
    public Sprite bPuddle;
    public Sprite bPuddleBig;
    public Sprite bSplash;
    public Sprite bMudCloud;
    public Sprite bMudBurst;
    public Sprite bBlood;
    public Sprite bMoss;
    public Sprite bEyes;

    private bool enraged;
    private bool hiddenInMud;

    private void ChooseBogAttack(float dx)
    {
        float r = Random.value;

        if (!enraged && currentHealth < maxHealth * 0.5f)
        {
            enraged = true;
            StartCoroutine(BogSpit(true));
            return;
        }

        if (dx > 13f)
            return;

        bool ground = GroundAhead(4.0f);

        if (dx <= 3.6f)
        {
            if (r < 0.55f) StartCoroutine(BogClaw());
            else if (r < 0.70f && ground) StartCoroutine(BogLunge());
            else StartCoroutine(BogDive());
        }
        else if (dx <= 8f)
        {
            if (r < 0.40f && ground) StartCoroutine(BogLunge());
            else if (r < 0.75f) StartCoroutine(BogDive());
            else StartCoroutine(BogSpit(false));
        }
        else
        {
            if (r < 0.45f) StartCoroutine(BogSpit(false));
            else StartCoroutine(BogDive());
        }
    }

    // ---------------------------------------------------------
    // CLAW COMBO
    // ---------------------------------------------------------

    private IEnumerator BogClaw()
    {
        BeginAttack("bc_Claw");
        yield return new WaitForSeconds(0.17f);

        if (dead) yield break;
        body.linearVelocity = new Vector2(facing * 3.5f, body.linearVelocity.y);
        Show("Claw Fx", bClaw1, transform.position + new Vector3(facing * 2.7f, 1.7f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.25f, 8);
        DamageBox(new Vector2(2.5f, 1.2f), new Vector2(3.8f, 2.6f), bogClawDamage);

        yield return new WaitForSeconds(0.25f);

        if (dead) yield break;
        body.linearVelocity = new Vector2(facing * 3.0f, body.linearVelocity.y);
        Show("Claw Fx 2", bClaw2, transform.position + new Vector3(facing * 2.9f, 1.9f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.28f, 8);
        Show("Claw Moss", bMoss, transform.position + new Vector3(facing * 2.6f, 1.2f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.4f, 9);
        DamageBox(new Vector2(2.6f, 1.2f), new Vector2(4.0f, 2.6f), bogClawDamage);

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("bc_Claw") - 0.42f) + 0.1f);
        EndAttack(0f);
    }

    // ---------------------------------------------------------
    // BOG LUNGE
    // ---------------------------------------------------------

    private IEnumerator BogLunge()
    {
        BeginAttack("bc_Lunge");
        yield return new WaitForSeconds(0.24f);

        if (dead) yield break;

        float gy = FeetY();
        Show("Lunge Trail", bTrail, new Vector3(transform.position.x + facing * 1.0f, gy + 0.4f, 0f), new Vector2(facing * 1.6f, 1.6f), 0.5f, 5);
        body.linearVelocity = new Vector2(facing * 13f, 3.5f);

        float t = 0f;
        bool hit = false;

        while (!dead && t < 0.42f)
        {
            yield return null;
            t += Time.deltaTime;

            if (!hit)
                hit = DamageBox(new Vector2(1.2f, 1.3f), new Vector2(4.2f, 2.6f), bogLungeDamage);
        }

        if (dead) yield break;

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        gy = FeetY();
        Show("Lunge Dust", bDust, new Vector3(transform.position.x + facing * 0.8f, gy + 0.6f, 0f), new Vector2(facing * 1.6f, 1.6f), 0.5f, 6);
        Show("Lunge Vines", bVineGrab, new Vector3(transform.position.x - facing * 0.6f, gy + 0.9f, 0f), new Vector2(facing * 1.3f, 1.3f), 0.5f, 6);

        yield return new WaitForSeconds(Mathf.Max(0.15f, ClipLength("bc_Lunge") - 0.24f - t) + 0.05f);
        EndAttack(0.4f);
    }

    // ---------------------------------------------------------
    // MUD DIVE
    // ---------------------------------------------------------

    private float GroundYAt(float x, float fromY)
    {
        RaycastHit2D h = Physics2D.Raycast(new Vector2(x, fromY), Vector2.down, 12f, groundMask);
        return h.collider != null ? h.point.y : float.NaN;
    }

    private void Hide(bool hide)
    {
        hiddenInMud = hide;
        if (sprite != null) sprite.enabled = !hide;
        if (bodyCol != null) bodyCol.enabled = !hide;
        body.simulated = !hide;

        if (hide)
            body.linearVelocity = Vector2.zero;
    }

    private IEnumerator BogDive()
    {
        BeginAttack("bc_Dive");
        float feetOffset = transform.position.y - FeetY();
        float gy = FeetY();

        Show("Dive Cloud", bMudCloud, new Vector3(transform.position.x, gy + 0.6f, 0f), new Vector2(2.2f, 2.2f), 0.7f, 6);
        yield return new WaitForSeconds(Mathf.Max(0.3f, ClipLength("bc_Dive")) - 0.05f);

        if (dead) yield break;
        Hide(true);

        // tunnel toward the warrior, following the ground
        float t = 0f;
        float x = transform.position.x;
        float dustTimer = 0f;

        while (!dead && t < 1.3f)
        {
            yield return null;
            t += Time.deltaTime;
            dustTimer -= Time.deltaTime;

            float targetX = PlayerCenter().x;
            if (Mathf.Abs(targetX - x) < 0.8f && t > 0.4f)
                break;

            float nx = x + Mathf.Sign(targetX - x) * 8f * Time.deltaTime;
            float ny = GroundYAt(nx, transform.position.y + 2.5f);

            if (float.IsNaN(ny))
                break;                       // the ground ends here

            x = nx;
            gy = ny;
            transform.position = new Vector3(x, gy + feetOffset, 0f);

            if (dustTimer <= 0f)
            {
                dustTimer = 0.14f;
                Show("Tunnel Dust", bDust, new Vector3(x, gy + 0.5f, 0f), new Vector2(Mathf.Sign(targetX - x) * 0.9f, 0.9f), 0.45f, 6);
            }
        }

        if (dead) yield break;

        // the warning: a mound of mud bubbles up where it will burst out
        Show("Mud Warning", bMudCloud, new Vector3(x, gy + 0.7f, 0f), new Vector2(2.4f, 2.4f), 0.6f, 6);
        Show("Mud Warning Vines", bSnare, new Vector3(x, gy + 0.9f, 0f), new Vector2(1.2f, 1.2f), 0.6f, 6);
        yield return new WaitForSeconds(0.6f);

        if (dead) yield break;

        // burst out (and face the warrior)
        float px = PlayerCenter().x;
        facing = px >= x ? 1 : -1;
        if (sprite != null) sprite.flipX = facing < 0;

        Hide(false);
        PlayState("bc_Reappear");
        Show("Mud Burst", bMudBurst, new Vector3(x, gy + 0.8f, 0f), new Vector2(2.4f, 2.4f), 0.55f, 8);
        Show("Burst Spikes", bVineSpikes, new Vector3(x, gy + 0.7f, 0f), new Vector2(1.4f, 1.8f), 0.5f, 7);
        DamageBox(new Vector2(0f, 1.3f), new Vector2(4.4f, 3.0f), bogBurstDamage);

        yield return new WaitForSeconds(ClipLength("bc_Reappear") + 0.1f);
        EndAttack(0.2f);
    }

    // ---------------------------------------------------------
    // TOXIC SPIT  (and the roar when it becomes enraged)
    // ---------------------------------------------------------

    private IEnumerator BogSpit(bool roar)
    {
        BeginAttack("bc_Roar");

        if (roar)
            Show("Rage Eyes", bEyes, transform.position + new Vector3(facing * 1.6f, 2.4f, 0f), new Vector2(facing * 1.4f, 1.4f), 0.9f, 9);

        yield return new WaitForSeconds(0.45f);

        if (dead) yield break;

        Vector2 from = (Vector2)transform.position + new Vector2(facing * 2.0f, 2.2f);
        Vector2 aim = AimFrom(from);
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        float[] spread = { -14f, 0f, 14f };

        for (int i = 0; i < spread.Length; i++)
        {
            float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
            SpitGlob(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
        }

        Show("Spit Splash", bSplash, new Vector3(from.x, from.y, 0f), new Vector2(facing * 0.9f, 0.9f), 0.3f, 9);

        if (roar)
        {
            moveSpeed *= 1.35f;
            attackCooldown *= 0.7f;
        }

        yield return new WaitForSeconds(Mathf.Max(0.2f, ClipLength("bc_Roar") - 0.45f) + 0.1f);
        EndAttack(0.3f);
    }

    private void SpitGlob(Vector2 from, Vector2 dir)
    {
        if (bSlime == null)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Toxic Glob", new Sprite[] { bSlime }, from, new Vector2(1.5f, 1.5f), 12f, 8);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        e.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        e.velocity = dir * 8.5f;
        e.lifetime = 2.2f;
        e.damage = bogSpitDamage;
        e.hitSize = new Vector2(0.8f, 0.6f);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = true;
        e.groundMask = groundMask;

        if (bSplash != null)
        {
            e.impactFrames = new Sprite[] { bSplash };
            e.impactFps = 12f;
            e.impactScale = 1.2f;
        }
    }

    // ---------------------------------------------------------
    // DEATH
    // ---------------------------------------------------------

    private void BogDeath()
    {
        if (hiddenInMud)
            Hide(false);

        StartCoroutine(BogDeathFx());
    }

    private IEnumerator BogDeathFx()
    {
        Vector3 at = transform.position;
        float gy = FeetY();

        Show("Death Blood", bBlood, at + new Vector3(0f, 1.2f, 0f), new Vector2(1.8f, 1.8f), 0.3f, 9);
        yield return new WaitForSeconds(0.45f);
        Show("Death Dust", bDust, new Vector3(at.x, gy + 0.7f, 0f), new Vector2(2.4f, 2.4f), 0.6f, 7);
        yield return new WaitForSeconds(0.4f);
        Show("Death Puddle", bPuddleBig, new Vector3(at.x, gy + 0.2f, 0f), new Vector2(2.6f, 2.6f), 2.2f, 4);
    }
}
