using System.Collections;
using UnityEngine;

// =============================================================
// TEMPLE ENEMIES  (Level 11)
//
//   JAGUAR WARRIOR   a fast golden cat that hunts you down
//       Claw Combo      two quick swipes with golden crescents
//       Pounce          crouches, leaps across the gap and lands with a dust burst
//       Roar            below half health it roars and becomes faster and more aggressive
//
//   TEMPLE GUARDIAN  a huge stone golem covered in glowing runes
//       Fist Strike     a heavy punch
//       Ground Slam     both fists down, rocks fly and two shockwaves race along the floor
//       Rune Guard      crosses its arms behind a golden barrier (takes much less damage)
//                       and answers with a shockwave when the guard drops
// =============================================================

public partial class GraveEnemyAI
{
    [Header("Temple enemies - damage")]
    public float clawDamage = 11f;
    public float pounceDamage = 16f;
    public float fistDamage = 20f;
    public float shockDamage = 12f;

    [Header("Temple enemies - pictures (set by the prefab)")]
    public Sprite tClaw1;
    public Sprite tClaw2;
    public Sprite tClaw3;
    public Sprite tMarks;
    public Sprite tStreak;
    public Sprite tLandA;
    public Sprite tLandB;
    public Sprite tGlow;
    public Sprite tSparks;
    public Sprite tRune;
    public Sprite tBlood;
    public Sprite tDustA;
    public Sprite tDustB;
    public Sprite tDisperse;
    public Sprite tFist;
    public Sprite tSpike;
    public Sprite tSpike2;
    public Sprite tRing;
    public Sprite tShockwave;
    public Sprite tOval;
    public Sprite tCircle;
    public Sprite tCrystal;
    public Sprite tRubbleA;
    public Sprite tRubbleB;
    public Sprite tPuff;

    private bool roared;

    private void ChooseTempleAttack(float dx)
    {
        float r = Random.value;

        if (kind == Kind.Jaguar)
        {
            if (!roared && currentHealth < maxHealth * 0.5f)
            {
                roared = true;
                StartCoroutine(JaguarRoar());
                return;
            }

            if (dx > 9f)
                return;

            if (dx <= 3.4f)
            {
                if (r < 0.62f || !GroundAhead(3.5f)) StartCoroutine(JaguarClaw());
                else StartCoroutine(JaguarPounce());
            }
            else if (r < 0.7f && GroundAhead(3.5f))
                StartCoroutine(JaguarPounce());
        }
        else
        {
            if (dx > 4.8f)
                return;

            if (r < 0.45f) StartCoroutine(GuardianFist());
            else if (r < 0.80f) StartCoroutine(GuardianSlam());
            else StartCoroutine(GuardianGuard());
        }
    }

    // ---------------------------------------------------------
    // JAGUAR WARRIOR
    // ---------------------------------------------------------

    private IEnumerator JaguarClaw()
    {
        BeginAttack("jw_Claw");
        yield return new WaitForSeconds(0.16f);

        if (dead) yield break;
        body.linearVelocity = new Vector2(facing * 4f, body.linearVelocity.y);
        Show("Claw Fx", tClaw1, transform.position + new Vector3(facing * 2.0f, 1.6f, 0f), new Vector2(facing * 2.2f, 2.2f), 0.22f, 8);
        DamageBox(new Vector2(1.9f, 1.4f), new Vector2(3.3f, 2.6f), clawDamage);

        yield return new WaitForSeconds(0.14f);

        if (dead) yield break;
        body.linearVelocity = new Vector2(facing * 2.5f, body.linearVelocity.y);
        Show("Claw Fx 2", tClaw2, transform.position + new Vector3(facing * 2.1f, 1.7f, 0f), new Vector2(facing * 2.6f, 2.6f), 0.25f, 8);
        Show("Claw Marks", tMarks, transform.position + new Vector3(facing * 2.4f, 1.4f, 0f), new Vector2(facing * 2.2f, 2.2f), 0.3f, 9);
        Show("Claw Dust", tDustA, transform.position + new Vector3(facing * 0.4f, 0.4f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.4f, 4);
        DamageBox(new Vector2(2.0f, 1.4f), new Vector2(3.5f, 2.6f), clawDamage);

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("jw_Claw") - 0.30f) + 0.1f);
        EndAttack(0f);
    }

    private IEnumerator JaguarPounce()
    {
        BeginAttack("jw_Pounce");
        yield return new WaitForSeconds(0.2f);

        if (dead) yield break;

        float gy = FeetY();
        Show("Pounce Streak", tStreak, new Vector3(transform.position.x, gy + 0.9f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.4f, 5);
        Show("Pounce Dust", tLandA, new Vector3(transform.position.x - facing * 0.6f, gy + 0.5f, 0f), new Vector2(facing * 2.0f, 2.0f), 0.4f, 6);
        body.linearVelocity = new Vector2(facing * 12f, 6.5f);

        float t = 0f;
        bool hit = false;

        while (!dead && t < 0.9f)
        {
            yield return null;
            t += Time.deltaTime;

            if (!hit)
                hit = DamageBox(new Vector2(0.9f, 1.3f), new Vector2(3.4f, 2.6f), pounceDamage);

            if (t > 0.2f && Grounded())
                break;
        }

        if (dead) yield break;

        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        gy = FeetY();
        Show("Land Burst", tLandB, new Vector3(transform.position.x + facing * 0.6f, gy + 0.7f, 0f), new Vector2(facing * 2.6f, 2.6f), 0.5f, 7);
        Show("Land Dust", tDustA, new Vector3(transform.position.x - facing * 0.4f, gy + 0.5f, 0f), new Vector2(facing * 2.2f, 2.2f), 0.45f, 6);

        float remaining = ClipLength("jw_Pounce") - 0.2f - t;
        yield return new WaitForSeconds(Mathf.Max(0.12f, remaining) + 0.05f);
        EndAttack(0.5f);
    }

    private IEnumerator JaguarRoar()
    {
        BeginAttack("jw_Roar");
        Show("Roar Glow", tGlow, transform.position + new Vector3(0f, 1.8f, 0f), new Vector2(4.2f, 4.2f), 0.9f, 7);
        yield return new WaitForSeconds(0.35f);

        if (dead) yield break;
        float gy = FeetY();
        Show("Roar Sparks", tSparks, transform.position + new Vector3(facing * 0.8f, 2.2f, 0f), new Vector2(facing * 3.4f, 3.4f), 0.6f, 8);
        Show("Roar Dust", tLandB, new Vector3(transform.position.x, gy + 0.7f, 0f), new Vector2(3.6f, 3.0f), 0.6f, 6);
        Show("Roar Rune", tRune, transform.position + new Vector3(0f, 3.6f, 0f), new Vector2(2.4f, 2.4f), 0.8f, 8);

        yield return new WaitForSeconds(Mathf.Max(0.2f, ClipLength("jw_Roar") - 0.35f) + 0.1f);

        moveSpeed *= 1.45f;
        attackCooldown *= 0.6f;
        EndAttack(0f);
        StartCoroutine(JaguarRage());
    }

    // golden aura while enraged
    private IEnumerator JaguarRage()
    {
        float t = 0f;

        while (!dead && t < 8f)
        {
            Show("Rage Glow", tGlow, transform.position + new Vector3(0f, 1.6f, 0f), new Vector2(3.2f, 3.2f), 0.55f, 4);
            yield return new WaitForSeconds(0.6f);
            t += 0.6f;
        }

        moveSpeed /= 1.45f;
        attackCooldown /= 0.6f;
    }

    // ---------------------------------------------------------
    // TEMPLE GUARDIAN
    // ---------------------------------------------------------

    private IEnumerator GuardianFist()
    {
        BeginAttack("tg_Fist");
        Show("Fist Rune", tRune, transform.position + new Vector3(facing * 1.2f, 2.4f, 0f), new Vector2(1.8f, 1.8f), 0.4f, 8);
        yield return new WaitForSeconds(0.38f);

        if (dead) yield break;
        float gy = FeetY();
        DamageBox(new Vector2(3.0f, 2.0f), new Vector2(4.2f, 3.4f), fistDamage);
        Show("Fist Fx", tFist, transform.position + new Vector3(facing * 3.2f, 2.0f, 0f), new Vector2(facing * 2.6f, 2.6f), 0.3f, 8);
        Show("Fist Dust", tPuff, new Vector3(transform.position.x + facing * 3.0f, gy + 0.6f, 0f), new Vector2(facing * 2.2f, 2.2f), 0.45f, 6);

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("tg_Fist") - 0.38f) + 0.2f);
        EndAttack(0.2f);
    }

    private void Shockwave(int dir, float gy, float damage)
    {
        if (tShockwave == null)
            return;

        IgnivarEffect e = IgnivarEffect.Create("Temple Shockwave", new Sprite[] { tShockwave }, new Vector3(transform.position.x + dir * 2.4f, gy + 0.5f, 0f), new Vector2(dir * 1.5f, 1.5f), 12f, 6);
        e.velocity = new Vector2(dir * 9f, 0f);
        e.lifetime = 0.9f;
        e.damage = damage;
        e.hitSize = new Vector2(2.6f, 1.1f);
        e.vanishOnPlayerHit = true;
        e.explodeOnGround = false;
    }

    private IEnumerator GuardianSlam()
    {
        BeginAttack("tg_Slam");
        Show("Slam Rune", tRune, transform.position + new Vector3(0f, 5.4f, 0f), new Vector2(2.2f, 2.2f), 0.6f, 8);
        yield return new WaitForSeconds(0.52f);

        if (dead) yield break;
        float gy = FeetY();
        float x = transform.position.x;

        DamageBox(new Vector2(0f, 1.2f), new Vector2(7.4f, 2.8f), slamDamage);
        Show("Slam Spike", tSpike, new Vector3(x + facing * 2.6f, gy + 1.5f, 0f), new Vector2(facing * 3.2f, 3.2f), 0.5f, 8);
        Show("Slam Spike 2", tSpike2, new Vector3(x - facing * 2.6f, gy + 1.5f, 0f), new Vector2(-facing * 3.0f, 3.0f), 0.5f, 8);
        Show("Slam Ring", tRing, new Vector3(x, gy + 0.6f, 0f), new Vector2(3.4f, 3.0f), 0.6f, 7);
        Show("Slam Rubble", tRubbleA, new Vector3(x + facing * 1.2f, gy + 0.8f, 0f), new Vector2(facing * 2.6f, 2.6f), 0.5f, 6);
        Shockwave(1, gy, shockDamage);
        Shockwave(-1, gy, shockDamage);

        yield return new WaitForSeconds(Mathf.Max(0f, ClipLength("tg_Slam") - 0.52f) + 0.3f);
        EndAttack(0.6f);
    }

    private IEnumerator GuardianGuard()
    {
        BeginAttack("tg_Guard");
        guarding = true;
        Show("Guard Barrier", tOval, transform.position + new Vector3(facing * 2.0f, 2.3f, 0f), new Vector2(facing * 2.6f, 2.6f), 1.9f, 8);

        float t = 0f;

        while (!dead && t < 2.0f)
        {
            if (t > 0.1f && Mathf.Repeat(t, 0.5f) < Time.deltaTime)
                Show("Guard Rune", tRune, transform.position + new Vector3(0f, 2.6f, 0f), new Vector2(2.2f, 2.2f), 0.4f, 9);

            t += Time.deltaTime;
            yield return null;
        }

        if (dead) yield break;

        // the barrier breaks outward
        guarding = false;
        float gy = FeetY();
        Show("Guard Burst", tCircle, transform.position + new Vector3(facing * 2.0f, 2.3f, 0f), new Vector2(2.8f, 2.8f), 0.4f, 8);
        Shockwave(facing, gy, shockDamage * 0.7f);

        yield return new WaitForSeconds(0.25f);
        EndAttack(0.3f);
    }

    // ---------------------------------------------------------
    // DEATH EFFECTS
    // ---------------------------------------------------------

    private void TempleDeath()
    {
        StartCoroutine(TempleDeathFx());
    }

    private IEnumerator TempleDeathFx()
    {
        Vector3 at = transform.position;
        float gy = FeetY();

        if (kind == Kind.Jaguar)
        {
            Show("Death Hit", tBlood, at + new Vector3(0f, 1.6f, 0f), new Vector2(2.2f, 2.2f), 0.3f, 8);
            yield return new WaitForSeconds(0.3f);
            Show("Death Dust", tDustB, new Vector3(at.x, gy + 0.6f, 0f), new Vector2(3.0f, 3.0f), 0.8f, 7);
            yield return new WaitForSeconds(0.6f);
            Show("Death Disperse", tDisperse, new Vector3(at.x, gy + 1.0f, 0f), new Vector2(3.4f, 3.4f), 1.2f, 7);
        }
        else
        {
            Show("Death Dust", tPuff, new Vector3(at.x, gy + 1.0f, 0f), new Vector2(4.0f, 4.0f), 0.7f, 7);
            yield return new WaitForSeconds(0.4f);
            Show("Death Rubble", tRubbleA, new Vector3(at.x, gy + 0.9f, 0f), new Vector2(3.6f, 3.6f), 0.9f, 7);
            yield return new WaitForSeconds(0.5f);
            Show("Death Crystal", tCrystal, new Vector3(at.x, gy + 1.4f, 0f), new Vector2(3.4f, 3.4f), 1.2f, 8);
            Show("Death Rubble 2", tRubbleB, new Vector3(at.x + 0.8f, gy + 0.8f, 0f), new Vector2(3.2f, 3.2f), 1.0f, 7);
        }
    }
}
