using System.Collections;
using UnityEngine;

// =============================================================
// LAVA REGION (Level 8)
//
// LAVA TURTLE  (slow, heavy tank)
//   Molten Bite   a fiery bite with a burning crescent
//   Basalt Rush   lowers its shell and charges, leaving a lava trail
//   Shellquake    rears up and slams: ground cracks and two lava waves race along the floor
//   Below half health its shell glows and it moves and attacks faster
//
// LAVA SERPENT  (fast ground attacker)
//   Molten Lunge  coils up, then flings its whole body at you
//   Magma Spit    spits three fireballs that burst on impact
//   Ember Slither  fast crawling approach
// =============================================================

public partial class GraveEnemyAI
{
    [Header("Lava - damage")]
    public float lavaBiteDamage = 14f;
    public float lavaRushDamage = 18f;
    public float lavaQuakeDamage = 16f;
    public float lavaWaveDamage = 12f;
    public float lavaLungeDamage = 14f;
    public float lavaSpitDamage = 10f;

    [Header("Lava - pictures (set by the prefab)")]
    public Sprite lBite;
    public Sprite lBiteB;
    public Sprite lTrailA;
    public Sprite lTrailB;
    public Sprite lQuakeA;
    public Sprite lQuakeB;
    public Sprite lMagma;
    public Sprite lDebris;
    public Sprite lDebrisB;
    public Sprite lBurst;
    public Sprite lCrack;
    public Sprite lWave;
    public Sprite lDustA;
    public Sprite lDustB;
    public Sprite lFire;
    public Sprite[] lGlow;
    public Sprite[] sBall;
    public Sprite[] sBoom;

    private bool lavaEnraged;

    private void ChooseLavaAttack(float dx)
    {
        if (kind == Kind.Turtle) ChooseTurtleAttack(dx);
        else ChooseSerpentAttack(dx);
    }

    // ---------------------------------------------------------
    // LAVA TURTLE
    // ---------------------------------------------------------

    private void ChooseTurtleAttack(float dx)
    {
        if (!lavaEnraged && currentHealth < maxHealth * 0.5f)
        {
            lavaEnraged = true;
            moveSpeed *= 1.4f;
            attackCooldown *= 0.7f;
            Show("Shell Glow", lGlow != null && lGlow.Length > 3 ? lGlow[3] : null, transform.position + new Vector3(0f, 2.2f, 0f), new Vector2(3f, 3f), 1.2f, 9);
        }

        float r = Random.value;

        if (dx > 12f)
            return;

        if (dx <= 4.2f)
        {
            if (r < 0.5f) StartCoroutine(TurtleBite());
            else StartCoroutine(TurtleQuake());
        }
        else if (dx <= 9f)
        {
            if (r < 0.5f && GroundAhead(4.0f)) StartCoroutine(TurtleRush());
            else StartCoroutine(TurtleQuake());
        }
        else
        {
            if (GroundAhead(4.0f)) StartCoroutine(TurtleRush());
        }
    }

    private IEnumerator TurtleBite()
    {
        BeginAttack("lt_Bite");
        yield return new WaitForSeconds(0.30f);

        if (dead) yield break;
        body.linearVelocity = new Vector2(facing * 2.5f, body.linearVelocity.y);
        Show("Bite Fx", lBite, transform.position + new Vector3(facing * 2.8f, 1.6f, 0f), new Vector2(facing * 1.8f, 1.8f), 0.3f, 8);
        DamageBox(new Vector2(2.9f, 1.4f), new Vector2(3.6f, 2.6f), lavaBiteDamage);

        yield return new WaitForSeconds(Mathf.Max(0.15f, ClipLength("lt_Bite") - 0.30f) + 0.05f);
        EndAttack(0f);
    }

    private IEnumerator TurtleRush()
    {
        BeginAttack("lt_Rush");
        yield return new WaitForSeconds(0.25f);

        if (dead) yield break;

        float t = 0f;
        bool hit = false;
        float trailTimer = 0f;

        while (!dead && t < 0.85f)
        {
            yield return null;
            t += Time.deltaTime;
            trailTimer -= Time.deltaTime;

            if (!GroundAhead(2.4f))
                break;

            body.linearVelocity = new Vector2(facing * 11f, body.linearVelocity.y);

            if (trailTimer <= 0f)
            {
                trailTimer = 0.12f;
                float gy = FeetY();
                Show("Rush Trail", lTrailB, new Vector3(transform.position.x - facing * 1.6f, gy + 0.5f, 0f), new Vector2(facing * 1.3f, 1.3f), 0.5f, 4);
                Show("Rush Dust", lDustA, new Vector3(transform.position.x - facing * 2.2f, gy + 0.6f, 0f), new Vector2(facing * 1.2f, 1.2f), 0.4f, 6);
            }

            if (!hit)
                hit = DamageBox(new Vector2(0.9f, 1.4f), new Vector2(5.2f, 2.8f), lavaRushDamage);
        }

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        if (dead) yield break;

        Show("Rush End", lBurst, new Vector3(transform.position.x + facing * 2.2f, FeetY() + 0.9f, 0f), new Vector2(1.4f, 1.4f), 0.4f, 8);
        yield return new WaitForSeconds(0.45f);
        EndAttack(0.3f);
    }

    private IEnumerator TurtleQuake()
    {
        BeginAttack("lt_Quake");
        yield return new WaitForSeconds(0.62f);

        if (dead) yield break;

        float gy = FeetY();
        Vector3 at = new Vector3(transform.position.x + facing * 2.4f, gy, 0f);

        Show("Quake Crack", lCrack, at + new Vector3(0f, 0.3f, 0f), new Vector2(1.8f, 1.8f), 0.8f, 3);
        Show("Quake Burst", lBurst, at + new Vector3(0f, 1.0f, 0f), new Vector2(1.9f, 1.9f), 0.45f, 8);
        Show("Quake Fire", lQuakeA, at + new Vector3(0f, 1.1f, 0f), new Vector2(1.5f, 1.5f), 0.6f, 7);
        Show("Quake Debris", lDebris, at + new Vector3(0f, 1.6f, 0f), new Vector2(1.6f, 1.6f), 0.7f, 9);
        DamageBox(new Vector2(2.4f, 1.0f), new Vector2(7.0f, 2.6f), lavaQuakeDamage);

        LavaWave(at, 1);
        LavaWave(at, -1);

        yield return new WaitForSeconds(Mathf.Max(0.2f, ClipLength("lt_Quake") - 0.62f) + 0.1f);
        EndAttack(0.3f);
    }

    private void LavaWave(Vector3 from, int dir)
    {
        if (lWave == null)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Lava Wave", new Sprite[] { lWave }, new Vector3(from.x + dir * 1.6f, from.y + 0.7f, 0f), new Vector2(dir * 1.3f, 1.3f), 8f, 7);
        e.velocity = new Vector2(dir * 9f, 0f);
        e.lifetime = 1.4f;
        e.damage = lavaWaveDamage;
        e.hitSize = new Vector2(2.2f, 0.9f);
        e.vanishOnPlayerHit = false;
        e.explodeOnGround = false;
    }

    // ---------------------------------------------------------
    // LAVA SERPENT
    // ---------------------------------------------------------

    private void ChooseSerpentAttack(float dx)
    {
        float r = Random.value;

        if (dx > 14f)
            return;

        if (dx <= 5f)
        {
            if (r < 0.65f && GroundAhead(4.0f)) StartCoroutine(SerpentLunge());
            else StartCoroutine(SerpentSpit());
        }
        else
        {
            if (r < 0.5f) StartCoroutine(SerpentSpit());
            else if (GroundAhead(4.0f)) StartCoroutine(SerpentLunge());
        }
    }

    private IEnumerator SerpentLunge()
    {
        BeginAttack("ls_Lunge");
        yield return new WaitForSeconds(0.55f);          // coil

        if (dead) yield break;

        Show("Lunge Embers", lMagma, transform.position + new Vector3(0f, 1.2f, 0f), new Vector2(1.6f, 1.6f), 0.5f, 8);
        body.linearVelocity = new Vector2(facing * 14f, 4f);

        float t = 0f;
        bool hit = false;

        while (!dead && t < 0.45f)
        {
            yield return null;
            t += Time.deltaTime;

            if (!hit)
                hit = DamageBox(new Vector2(1.6f, 1.0f), new Vector2(5.4f, 2.4f), lavaLungeDamage);
        }

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        if (dead) yield break;

        Show("Lunge Burst", lMagma, new Vector3(transform.position.x + facing * 1.2f, FeetY() + 0.8f, 0f), new Vector2(1.6f, 1.6f), 0.5f, 8);
        yield return new WaitForSeconds(Mathf.Max(0.1f, ClipLength("ls_Lunge") - 0.55f - t) + 0.05f);
        EndAttack(0.2f);
    }

    private IEnumerator SerpentSpit()
    {
        BeginAttack("ls_Spit");
        yield return new WaitForSeconds(0.5f);

        if (dead) yield break;

        Vector2 from = (Vector2)transform.position + new Vector2(facing * 1.8f, 2.6f);
        Vector2 aim = AimFrom(from);
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        float[] spread = { -12f, 0f, 12f };

        for (int i = 0; i < spread.Length; i++)
        {
            float a = (baseAngle + spread[i]) * Mathf.Deg2Rad;
            Fireball(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
        }

        yield return new WaitForSeconds(Mathf.Max(0.2f, ClipLength("ls_Spit") - 0.5f) + 0.05f);
        EndAttack(0.3f);
    }

    private void Fireball(Vector2 from, Vector2 dir)
    {
        if (sBall == null || sBall.Length == 0)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Magma Fireball", sBall, from, new Vector2(1.4f, 1.4f), 14f, 8);
        e.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        e.velocity = dir * 9f;
        e.lifetime = 2.2f;
        e.damage = lavaSpitDamage;
        e.hitSize = new Vector2(0.8f, 0.6f);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = true;
        e.groundMask = groundMask;

        if (sBoom != null && sBoom.Length > 0)
        {
            e.impactFrames = sBoom;
            e.impactFps = 14f;
            e.impactScale = 1.0f;
        }
    }

    // ---------------------------------------------------------
    // DEATH
    // ---------------------------------------------------------

    private void LavaDeath()
    {
        StartCoroutine(LavaDeathFx());
    }

    private IEnumerator LavaDeathFx()
    {
        Vector3 at = transform.position;
        float gy = FeetY();

        Show("Death Embers", lMagma, at + new Vector3(0f, 1.3f, 0f), new Vector2(2f, 2f), 0.8f, 9);
        yield return new WaitForSeconds(0.5f);
        Show("Death Debris", lDebris, new Vector3(at.x, gy + 0.9f, 0f), new Vector2(2f, 2f), 0.8f, 8);
        if (kind == Kind.Turtle)
        {
            Show("Death Burst", lBurst, new Vector3(at.x, gy + 1.0f, 0f), new Vector2(1.8f, 1.8f), 0.5f, 9);
            yield return new WaitForSeconds(0.3f);
            Show("Death Cinders", lCrack, new Vector3(at.x, gy + 0.2f, 0f), new Vector2(1.6f, 1.6f), 2.0f, 3);
        }
    }
}
