using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Clean rebuild of the Grave Knight and the Coffin Mimic: only the character animations of the sheets, no effects.
public static partial class GraveEnemyBuilder
{
    private static List<F> OnlyBodies(List<F> all)
    {
        List<F> l = new List<F>();
        foreach (F f in all) if (!f.name.Contains("_fx_")) l.Add(f);
        return l;
    }

    private static void Ids2(List<F> l, string prefix, params int[] ids)
    {
        for (int i = 0; i < ids.Length; i++) l.Add(new F(prefix + i, ids[i], 'f'));
    }

    private static List<F> MimicBodies()
    {
        List<F> l = new List<F>();
        Ids2(l, "cm_idle_", 3, 4, 15, 7, 8, 9, 10);
        Ids2(l, "cm_wake_", 16, 11, 2, 12, 13, 14, 17);
        l.Add(new F("cm_hop_0", 24, 'f')); l.Add(new F("cm_hop_1", new int[] { 126, 240, 212, 332 }, 'f')); l.Add(new F("cm_hop_2", new int[] { 212, 222, 302, 310 }, 'f')); l.Add(new F("cm_hop_3", 26, 'f')); l.Add(new F("cm_hop_4", 27, 'f')); l.Add(new F("cm_hop_5", 28, 'f'));
        l.Add(new F("cm_slam_0", 31, 'f')); l.Add(new F("cm_slam_1", 21, 'f')); l.Add(new F("cm_slam_2", 22, 'f'));
        F s3 = new F("cm_slam_3", new int[] { 1040, 238, 1284, 370 }, 'f'); s3.pivX = 1135; l.Add(s3);
        l.Add(new F("cm_slam_4", 29, 'f')); l.Add(new F("cm_slam_5", 32, 'f'));
        l.Add(new F("cm_lunge_0", 44, 'f'));
        l.Add(new F("cm_lunge_1", new int[] { 124, 438, 220, 514 }, 'f'));
        l.Add(new F("cm_lunge_2", new int[] { 220, 438, 318, 514 }, 'f'));
        l.Add(new F("cm_lunge_3", new int[] { 325, 444, 426, 526 }, 'f'));
        l.Add(new F("cm_lunge_4", new int[] { 426, 444, 562, 526 }, 'f'));
        l.Add(new F("cm_lunge_5", new int[] { 562, 444, 675, 526 }, 'f'));
        l.Add(new F("cm_lunge_6", 46, 'f'));
        Ids2(l, "cm_burst_", 37, 38, 39, 40, 49, 51, 52);
        Ids2(l, "cm_hurt_", 60, 61, 64, 62, 65, 66);
        Ids2(l, "cm_death_", 67, 55, 63, 69, 71, 73);
        return l;
    }

    public static string SliceFresh()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Slice("GraveKnight", KnightWithFx()));
        sb.AppendLine(Slice("CoffinMimic", MimicWithFx()));
        return sb.ToString();
    }

    private static Clip C(string name, float fps, bool loop, float scale, params string[] frames)
    {
        Clip c = new Clip(name, "x", fps, loop, scale, 0);
        c.frames = frames;
        return c;
    }

    private static string[] N(string prefix, params int[] idx)
    {
        string[] a = new string[idx.Length];
        for (int i = 0; i < idx.Length; i++) a[i] = prefix + idx[i];
        return a;
    }

    private static List<Clip> KnightFresh()
    {
        float b = KnightBase; List<Clip> l = new List<Clip>();
        l.Add(C("gk_Idle", 8f, true, b, N("gk_idle_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("gk_Walk", 9f, true, b, N("gk_walk_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("gk_Run", 14f, true, b, N("gk_walk_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("gk_Slash", 8f, false, b, N("gk_slash_", 0, 0, 1, 2, 3, 4, 5)));
        l.Add(C("gk_Heavy", 8f, false, b, N("gk_heavy_", 0, 1, 1, 1, 2, 3, 3, 4, 5, 6)));
        l.Add(C("gk_Guard", 10f, false, b, N("gk_guard_", 0, 1, 2, 3, 4)));
        l.Add(C("gk_Hurt", 12f, false, b, N("gk_hurt_", 0, 1, 2, 3)));
        l.Add(C("gk_Death", 8f, false, b, N("gk_death_", 0, 1, 2, 3, 4, 5)));
        return l;
    }

    private static List<Clip> MimicFresh()
    {
        float b = MimicBase; List<Clip> l = new List<Clip>();
        l.Add(C("cm_Idle", 8f, true, b, N("cm_idle_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("cm_Wake", 10f, false, b, N("cm_wake_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("cm_Walk", 9f, true, b, N("cm_hop_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("cm_Run", 13f, true, b, N("cm_hop_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("cm_Slam", 9f, false, b, N("cm_slam_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("cm_Lunge", 12f, false, b, N("cm_lunge_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("cm_Burst", 9f, false, b, N("cm_burst_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("cm_Hurt", 12f, false, b, N("cm_hurt_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("cm_Death", 8f, false, b, N("cm_death_", 0, 1, 2, 3, 4, 5)));
        return l;
    }

    public static string BuildFresh()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Build("GraveKnight", KnightFresh()));
        sb.AppendLine(Build("CoffinMimic", MimicFresh()));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    public static string BuildFreshPrefabs()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Prefab("GraveKnight", GraveEnemyAI.Kind.Knight));
        sb.AppendLine(Prefab("CoffinMimic", GraveEnemyAI.Kind.Mimic));
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }


    private static List<F> KnightWithFx()
    {
        List<F> l = OnlyBodies(Knight());
        l.Add(new F("gk_fx_slash", 52, 'm'));
        l.Add(new F("gk_fx_heavy", new int[] { 210, 668, 368, 790 }, 'm'));
        l.Add(new F("gk_fx_impact", 53, 'm'));
        l.Add(new F("gk_fx_shock", 55, 'm'));
        l.Add(new F("gk_fx_burst", 56, 'm'));
        l.Add(new F("gk_fx_fire", new int[] { 1206, 714, 1294, 800 }, 'm'));
        l.Add(new F("gk_fx_shield", 61, 'm'));
        l.Add(new F("gk_fx_aura", new int[] { 222, 848, 370, 972 }, 'm'));
        l.Add(new F("gk_fx_dust", 84, 'm'));
        return l;
    }

    private static List<F> MimicWithFx()
    {
        List<F> l = MimicBodies();
        l.Add(new F("cm_fx_reveal", new int[] { 160, 758, 262, 848 }, 'm'));
        l.Add(new F("cm_fx_spirit", new int[] { 160, 880, 262, 962 }, 'm'));
        l.Add(new F("cm_fx_slam", 91, 'm'));
        l.Add(new F("cm_fx_lungetrail", 82, 'm'));
        l.Add(new F("cm_fx_dust", 126, 'm'));
        l.Add(new F("cm_fx_ghost", 113, 'm'));
        l.Add(new F("cm_fx_orb", 114, 'm'));
        l.Add(new F("cm_fx_bone", 94, 'm'));
        return l;
    }

    private static void AssignClassicFx(GraveEnemyAI ai, GraveEnemyAI.Kind kind, Dictionary<string, Sprite> sp)
    {
        if (kind == GraveEnemyAI.Kind.Knight)
        {
            ai.bigScale = 1.3f; ai.maxHealth = 120f; ai.detectionRange = 14f; ai.moveSpeed = 2.4f; ai.attackRange = 3.7f; ai.attackCooldown = 1.5f;
            ai.slashDamage = 10f; ai.heavyDamage = 22f;
            ai.fxSlash = One(sp, "gk_fx_slash"); ai.fxHeavy = One(sp, "gk_fx_heavy"); ai.fxImpact = One(sp, "gk_fx_impact");
            ai.fxShock = One(sp, "gk_fx_shock"); ai.fxBurst = One(sp, "gk_fx_burst"); ai.fxFire = One(sp, "gk_fx_fire");
            ai.fxGuard = One(sp, "gk_fx_shield"); ai.fxAura = One(sp, "gk_fx_aura"); ai.fxTrail = One(sp, "gk_fx_dust");
            ai.fxDeathBoom = One(sp, "gk_fx_burst");
        }
        else
        {
            ai.bigScale = 1.3f; ai.maxHealth = 90f; ai.detectionRange = 7f; ai.moveSpeed = 3.2f; ai.attackRange = 3.9f; ai.attackCooldown = 1.6f;
            ai.lungeDamage = 14f; ai.slamDamage = 18f; ai.boneDamage = 8f;
            ai.fxLidOpen = One(sp, "cm_fx_reveal"); ai.fxDeathBoom = One(sp, "cm_fx_spirit"); ai.fxSlam = One(sp, "cm_fx_slam");
            ai.fxLungeTrail = One(sp, "cm_fx_lungetrail"); ai.fxDust = One(sp, "cm_fx_dust"); ai.fxGhostTrail = One(sp, "cm_fx_ghost");
            ai.fxMouthGlow = One(sp, "cm_fx_orb"); ai.fxBone = One(sp, "cm_fx_bone");
        }
    }
}
