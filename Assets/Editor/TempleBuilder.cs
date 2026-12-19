using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Jaguar Warrior and Temple Guardian (Level 11).
// Each has its own folder: Assets/Assets2/Enemies/<Name>/{Prefab,Animations,Sprites}
// Run in this order: TempleSlice -> TempleBuild -> TemplePrefabs
public static partial class GraveEnemyBuilder
{
    private const float JaguarBase = 3.4f;
    private const float GuardianBase = 4.0f;

    private static F Rc(string n, int x0, int y0, int x1, int y1, char piv) { return new F(n, new int[] { x0, y0, x1, y1 }, piv); }

    private static List<F> JaguarFrames()
    {
        List<F> l = new List<F>();
        l.Add(Rc("jw_idle_0", 244, 86, 337, 194, 'f')); l.Add(Rc("jw_idle_1", 337, 86, 432, 194, 'f'));
        l.Add(Rc("jw_idle_2", 438, 86, 532, 194, 'f')); l.Add(Rc("jw_idle_3", 532, 86, 628, 194, 'f'));
        Ids(l, "jw_walk_", 'f', 6, 7, 8, 9, 10);
        l.Add(new F("jw_run_0", 11, 'f'));
        l.Add(Rc("jw_run_1", 1236, 88, 1330, 194, 'f')); l.Add(Rc("jw_run_2", 1330, 88, 1424, 194, 'f'));
        l.Add(new F("jw_run_3", 13, 'f'));
        l.Add(new F("jw_claw_0", 17, 'f')); l.Add(new F("jw_claw_1", 18, 'f')); l.Add(new F("jw_claw_2", 19, 'f'));
        l.Add(Rc("jw_claw_3", 576, 262, 694, 386, 'f')); l.Add(Rc("jw_claw_4", 694, 262, 818, 386, 'f'));
        Ids(l, "jw_hurt_", 'f', 21, 22, 23);
        l.Add(new F("jw_death_0", 24, 'f')); l.Add(new F("jw_death_1", 25, 'f'));
        l.Add(Rc("jw_death_2", 1322, 320, 1421, 382, 'f')); l.Add(Rc("jw_death_3", 1421, 320, 1522, 382, 'f'));
        Ids(l, "jw_pounce_", 'f', 34, 30, 28, 35, 36, 37);
        l.Add(new F("jw_roar_0", 31, 'f')); l.Add(new F("jw_roar_1", 32, 'f'));

        // effects
        l.Add(new F("jw_fx_claw1", 44, 'm')); l.Add(new F("jw_fx_claw2", 40, 'm')); l.Add(new F("jw_fx_claw3", 46, 'm'));
        l.Add(Rc("jw_fx_marks", 322, 640, 420, 740, 'm'));
        l.Add(new F("jw_fx_streak", 50, 'm')); l.Add(new F("jw_fx_landa", 51, 'm')); l.Add(new F("jw_fx_landb", 52, 'm'));
        l.Add(new F("jw_fx_hurt1", 54, 'm')); l.Add(new F("jw_fx_hurt2", 55, 'm')); l.Add(new F("jw_fx_hurt3", 56, 'm'));
        l.Add(new F("jw_fx_dust1", 57, 'm')); l.Add(new F("jw_fx_dust2", 61, 'm')); l.Add(new F("jw_fx_disperse", 59, 'm'));
        l.Add(new F("jw_fx_glow", 75, 'm')); l.Add(Rc("jw_fx_sparks", 500, 916, 592, 982, 'm'));
        l.Add(new F("jw_fx_rune", 77, 'm')); l.Add(new F("jw_fx_blood", 78, 'm'));
        l.Add(new F("jw_fx_trailrun", 79, 'm')); l.Add(new F("jw_fx_trailpounce", 80, 'm'));
        return l;
    }

    private static List<F> GuardianFrames()
    {
        List<F> l = new List<F>();
        l.Add(Rc("tg_idle_0", 8, 108, 102, 240, 'f')); l.Add(Rc("tg_idle_1", 104, 108, 201, 240, 'f'));
        l.Add(Rc("tg_idle_2", 201, 108, 296, 240, 'f')); l.Add(Rc("tg_idle_3", 296, 108, 392, 240, 'f'));
        l.Add(Rc("tg_idle_4", 394, 106, 488, 240, 'f'));
        l.Add(new F("tg_walk_0", 12, 'f')); l.Add(new F("tg_walk_1", 6, 'f')); l.Add(new F("tg_walk_2", 13, 'f'));
        l.Add(Rc("tg_walk_3", 756, 114, 837, 240, 'f')); l.Add(Rc("tg_walk_4", 837, 114, 924, 240, 'f'));
        l.Add(new F("tg_walk_5", 8, 'f'));
        Ids(l, "tg_run_", 'f', 14, 15, 10, 11, 16);
        l.Add(new F("tg_fist_0", 20, 'f'));
        l.Add(Rc("tg_fist_1", 96, 304, 194, 438, 'f')); l.Add(Rc("tg_fist_2", 194, 304, 282, 438, 'f'));
        l.Add(Rc("tg_fist_3", 282, 304, 385, 438, 'f')); l.Add(Rc("tg_fist_4", 385, 304, 498, 438, 'f'));
        l.Add(new F("tg_slam_0", 23, 'f')); l.Add(new F("tg_slam_1", 24, 'f'));
        l.Add(Rc("tg_slam_2", 686, 296, 770, 442, 'f')); l.Add(Rc("tg_slam_3", 770, 296, 862, 442, 'f'));
        l.Add(Rc("tg_slam_4", 862, 296, 980, 442, 'f')); l.Add(Rc("tg_slam_5", 980, 296, 1106, 442, 'f'));
        l.Add(Rc("tg_guard_0", 1122, 298, 1204, 438, 'f')); l.Add(Rc("tg_guard_1", 1204, 298, 1283, 438, 'f'));
        l.Add(Rc("tg_guard_2", 1283, 298, 1363, 438, 'f')); l.Add(Rc("tg_guard_3", 1363, 298, 1442, 438, 'f'));
        l.Add(Rc("tg_guard_4", 1442, 298, 1524, 438, 'f'));
        Ids(l, "tg_hurt_", 'f', 30, 31, 32, 33);
        Ids(l, "tg_death_", 'f', 34, 35, 38, 39, 41, 42, 43);

        // effects
        l.Add(new F("tg_fx_fist", 53, 'm')); l.Add(new F("tg_fx_fist2", 50, 'm')); l.Add(new F("tg_fx_fist3", 52, 'm'));
        l.Add(new F("tg_fx_spike", 55, 'm')); l.Add(new F("tg_fx_spike2", 56, 'm')); l.Add(new F("tg_fx_ring", 63, 'm'));
        l.Add(new F("tg_fx_shock", 64, 'm'));
        l.Add(new F("tg_fx_oval", 58, 'm')); l.Add(new F("tg_fx_circle", 59, 'm'));
        l.Add(new F("tg_fx_rune", 95, 'm')); l.Add(new F("tg_fx_crystal", 80, 'm'));
        l.Add(new F("tg_fx_rubA", 78, 'm')); l.Add(new F("tg_fx_rubB", 79, 'm')); l.Add(new F("tg_fx_puff", 85, 'm'));
        return l;
    }

    public static string TempleSlice()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Slice("JaguarWarrior", JaguarFrames()));
        sb.AppendLine(Slice("TempleGuardian", GuardianFrames()));
        return sb.ToString();
    }

    private static List<Clip> JaguarClips()
    {
        float b = JaguarBase; List<Clip> l = new List<Clip>();
        l.Add(C("jw_Idle", 7f, true, b, N("jw_idle_", 0, 1, 2, 3)));
        l.Add(C("jw_Walk", 9f, true, b, N("jw_walk_", 0, 1, 2, 3, 4)));
        l.Add(C("jw_Run", 14f, true, b, N("jw_run_", 0, 1, 2, 3)));
        l.Add(C("jw_Claw", 11f, false, b, N("jw_claw_", 0, 1, 2, 3, 4)));
        l.Add(C("jw_Pounce", 7f, false, b, N("jw_pounce_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("jw_Roar", 5f, false, b, N("jw_roar_", 0, 1, 1, 0)));
        l.Add(C("jw_Hurt", 12f, false, b, N("jw_hurt_", 0, 1, 2)));
        l.Add(C("jw_Death", 7f, false, b, N("jw_death_", 0, 1, 2, 3)));
        return l;
    }

    private static List<Clip> GuardianClips()
    {
        float b = GuardianBase; List<Clip> l = new List<Clip>();
        l.Add(C("tg_Idle", 6f, true, b, N("tg_idle_", 0, 1, 2, 3, 4)));
        l.Add(C("tg_Walk", 8f, true, b, N("tg_walk_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("tg_Run", 11f, true, b, N("tg_run_", 0, 1, 2, 3, 4)));
        l.Add(C("tg_Fist", 8f, false, b, N("tg_fist_", 0, 1, 2, 3, 4)));
        l.Add(C("tg_Slam", 7f, false, b, N("tg_slam_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("tg_Guard", 7f, false, b, N("tg_guard_", 0, 1, 2, 3, 4)));
        l.Add(C("tg_Hurt", 11f, false, b, N("tg_hurt_", 0, 1, 2, 3)));
        l.Add(C("tg_Death", 7f, false, b, N("tg_death_", 0, 1, 2, 3, 4, 5, 6)));
        return l;
    }

    public static string TempleBuild()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Build("JaguarWarrior", JaguarClips()));
        sb.AppendLine(Build("TempleGuardian", GuardianClips()));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    public static string TemplePrefabs()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(TemplePrefab("JaguarWarrior", GraveEnemyAI.Kind.Jaguar));
        sb.AppendLine(TemplePrefab("TempleGuardian", GraveEnemyAI.Kind.Guardian));
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static string TemplePrefab(string sheet, GraveEnemyAI.Kind kind)
    {
        Dictionary<string, Sprite> sp = Load(sheet);
        EnsureFolder(PrefabDir(sheet).TrimEnd('/'));
        string path = PrefabDir(sheet) + sheet + ".prefab";
        bool jag = kind == GraveEnemyAI.Kind.Jaguar;

        GameObject root = new GameObject(sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.mass = jag ? 6f : 14f;
        rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D cap = root.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Vertical;
        cap.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");
        if (jag) { cap.size = new Vector2(1.9f, 3.2f); cap.offset = new Vector2(0f, 1.6f); }
        else { cap.size = new Vector2(2.6f, 4.6f); cap.offset = new Vector2(0f, 2.3f); }

        float baseScale = jag ? JaguarBase : GuardianBase;
        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, jag ? "jw_idle_0" : "tg_idle_0");
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir(sheet) + sheet + ".controller");

        GraveEnemyAI ai = root.AddComponent<GraveEnemyAI>();
        ai.kind = kind;
        ai.animator = an;
        ai.sprite = sr;
        ai.bigScale = 1f;

        if (jag)
        {
            ai.maxHealth = 110f; ai.detectionRange = 13f; ai.moveSpeed = 3.4f; ai.attackRange = 3.0f; ai.attackCooldown = 1.3f;
            ai.clawDamage = 11f; ai.pounceDamage = 16f;
            ai.tClaw1 = One(sp, "jw_fx_claw1"); ai.tClaw2 = One(sp, "jw_fx_claw2"); ai.tClaw3 = One(sp, "jw_fx_claw3");
            ai.tMarks = One(sp, "jw_fx_marks"); ai.tStreak = One(sp, "jw_fx_streak");
            ai.tLandA = One(sp, "jw_fx_landa"); ai.tLandB = One(sp, "jw_fx_landb");
            ai.tGlow = One(sp, "jw_fx_glow"); ai.tSparks = One(sp, "jw_fx_sparks"); ai.tRune = One(sp, "jw_fx_rune");
            ai.tBlood = One(sp, "jw_fx_blood"); ai.tDustA = One(sp, "jw_fx_dust1"); ai.tDustB = One(sp, "jw_fx_dust2");
            ai.tDisperse = One(sp, "jw_fx_disperse");
            ai.fxTrail = One(sp, "jw_fx_trailrun");
            ai.fxHitSpark = One(sp, "jw_fx_hurt3");
        }
        else
        {
            ai.maxHealth = 170f; ai.detectionRange = 11f; ai.moveSpeed = 1.9f; ai.attackRange = 3.9f; ai.attackCooldown = 1.8f;
            ai.fistDamage = 20f; ai.slamDamage = 20f; ai.shockDamage = 12f; ai.guardTakes = 0.25f;
            ai.tFist = One(sp, "tg_fx_fist"); ai.tSpike = One(sp, "tg_fx_spike"); ai.tSpike2 = One(sp, "tg_fx_spike2");
            ai.tRing = One(sp, "tg_fx_ring"); ai.tShockwave = One(sp, "tg_fx_shock");
            ai.tOval = One(sp, "tg_fx_oval"); ai.tCircle = One(sp, "tg_fx_circle"); ai.tRune = One(sp, "tg_fx_rune");
            ai.tCrystal = One(sp, "tg_fx_crystal"); ai.tRubbleA = One(sp, "tg_fx_rubA"); ai.tRubbleB = One(sp, "tg_fx_rubB");
            ai.tPuff = One(sp, "tg_fx_puff");
            ai.fxGuard = One(sp, "tg_fx_circle");
            ai.fxHitSpark = One(sp, "tg_fx_puff");
        }

        root.AddComponent<EnemyHealthBar>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return "prefab " + path + " saved=" + (saved != null);
    }
}
