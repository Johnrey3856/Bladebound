using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Bog Crawler (Level 6). Folder: Assets/Assets2/Enemies/BogCrawler/{Prefab,Animations,Sprites}
// Run order: BogSlice -> BogBuild -> BogPrefab
public static partial class GraveEnemyBuilder
{
    private const float BogBase = 3.3f;
    private static List<int[]> bogComps;

    private const string BogRects = "bc_claw_0:11,506,134,576;bc_claw_1:144,493,310,580;bc_claw_2:320,493,482,579;bc_claw_3:482,497,644,576;bc_claw_4:651,506,797,576;bc_claw_5:808,509,927,581;bc_death_0:29,395,188,457;bc_death_1:197,397,352,459;bc_death_2:367,394,490,458;bc_death_3:501,390,634,459;bc_death_4:650,404,791,457;bc_death_5:808,419,954,457;bc_dive_0:13,743,149,792;bc_dive_1:160,745,290,796;bc_dive_2:302,747,421,802;bc_dive_3:431,739,560,804;bc_dive_4:573,758,708,806;bc_fx_claw1:1002,68,1173,136;bc_fx_claw2:999,150,1202,246;bc_fx_dust:1002,378,1214,438;bc_fx_grab:1236,167,1469,248;bc_fx_mudburst:1256,804,1477,863;bc_fx_mudcloud:1004,803,1227,864;bc_fx_puddle:1157,690,1266,730;bc_fx_puddlebig:1288,682,1404,741;bc_fx_slime:1008,679,1134,717;bc_fx_snare:1199,517,1325,609;bc_fx_spikes:1206,70,1498,139;bc_fx_splash:1427,668,1522,741;bc_fx_trail:999,266,1425,333;bc_fx_whip:1002,512,1175,609;bc_hurt_0:10,290,165,364;bc_hurt_1:182,286,310,364;bc_hurt_2:320,285,445,364;bc_hurt_3:472,293,591,364;bc_hurt_4:609,296,743,364;bc_idle_0:9,31,161,127;bc_idle_1:174,33,312,126;bc_idle_2:320,33,441,125;bc_idle_3:451,33,569,125;bc_idle_4:576,33,697,125;bc_idle_5:704,34,815,126;bc_idle_6:825,35,955,126;bc_lunge_0:7,627,128,704;bc_lunge_1:145,634,302,706;bc_lunge_2:320,598,497,692;bc_lunge_3:519,626,680,707;bc_lunge_4:703,640,829,714;bc_rise_0:20,823,129,879;bc_rise_1:144,823,265,879;bc_rise_2:276,825,370,880;bc_rise_3:380,820,468,879;bc_rise_4:480,834,591,879;bc_rise_5:599,828,707,879;bc_rise_6:720,825,849,879;bc_roar_0:10,920,128,1010;bc_roar_1:137,898,261,1009;bc_roar_2:271,897,391,1009;bc_roar_3:391,899,512,1009;bc_roar_4:523,923,639,1010;bc_roar_5:654,937,778,1009;bc_run_0:10,163,154,248;bc_run_1:161,164,314,245;bc_run_2:321,166,455,248;bc_run_3:465,166,609,250;bc_run_4:625,166,772,250;bc_run_5:780,168,950,250;";

    // frame rectangles measured on the cleaned sheet (the id argument is only a label now)
    private static F Bc(string n, int id, char piv)
    {
        foreach (string e in BogRects.Split(';'))
        {
            if (!e.StartsWith(n + ":")) continue;
            string[] v = e.Substring(n.Length + 1).Split(',');
            return Rc(n, int.Parse(v[0]), int.Parse(v[1]), int.Parse(v[2]), int.Parse(v[3]), piv);
        }
        throw new System.Exception("missing rect " + n);
    }

    private static void BcIds(List<F> l, string prefix, char piv, params int[] ids)
    {
        for (int i = 0; i < ids.Length; i++) l.Add(Bc(prefix + i, ids[i], piv));
    }

    private static List<F> BogFrames()
    {
        bogComps = null;
        List<F> l = new List<F>();
        BcIds(l, "bc_idle_", 'f', 0, 2, 3, 4, 5, 6, 7);
        BcIds(l, "bc_run_", 'f', 12, 14, 15, 16, 17, 18);

        l.Add(Rc("bc_hurt_0", 10, 290, 165, 366, 'f'));
        BcIds(l, "bc_hurt_", 'f', 23, 24, 25, 33);
        // renumber: hurt_0 is the rect, others follow as 1..4 (names fixed below)
        l.RemoveRange(l.Count - 4, 4);
        l.Add(Bc("bc_hurt_1", 23, 'f')); l.Add(Bc("bc_hurt_2", 24, 'f'));
        l.Add(Bc("bc_hurt_3", 25, 'f')); l.Add(Bc("bc_hurt_4", 33, 'f'));

        BcIds(l, "bc_death_", 'f', 29, 30, 31, 32, 34, 35);

        l.Add(Bc("bc_claw_0", 42, 'f')); l.Add(Bc("bc_claw_1", 43, 'f'));
        l.Add(Rc("bc_claw_2", 320, 493, 482, 579, 'f')); l.Add(Rc("bc_claw_3", 482, 493, 644, 579, 'f'));
        l.Add(Bc("bc_claw_4", 45, 'f')); l.Add(Bc("bc_claw_5", 46, 'f'));

        BcIds(l, "bc_lunge_", 'f', 60, 62, 53, 63, 64);

        l.Add(Rc("bc_dive_0", 10, 742, 160, 796, 'f'));
        l.Add(Bc("bc_dive_1", 73, 'f')); l.Add(Bc("bc_dive_2", 75, 'f'));
        l.Add(Bc("bc_dive_3", 77, 'f')); l.Add(Bc("bc_dive_4", 79, 'f'));

        l.Add(Rc("bc_rise_0", 10, 823, 129, 879, 'f'));
        l.Add(Bc("bc_rise_1", 72, 'f')); l.Add(Bc("bc_rise_2", 74, 'f')); l.Add(Bc("bc_rise_3", 76, 'f'));
        l.Add(Bc("bc_rise_4", 78, 'f')); l.Add(Bc("bc_rise_5", 80, 'f')); l.Add(Bc("bc_rise_6", 81, 'f'));

        l.Add(Bc("bc_roar_0", 85, 'f')); l.Add(Bc("bc_roar_1", 86, 'f'));
        l.Add(Rc("bc_roar_2", 271, 897, 391, 1009, 'f')); l.Add(Rc("bc_roar_3", 391, 897, 512, 1009, 'f'));
        l.Add(Bc("bc_roar_4", 88, 'f')); l.Add(Bc("bc_roar_5", 89, 'f'));

        // effects
        l.Add(Bc("bc_fx_claw1", 9, 'm')); l.Add(Bc("bc_fx_claw2", 19, 'm'));
        l.Add(Bc("bc_fx_spikes", 10, 'm')); l.Add(Bc("bc_fx_grab", 21, 'm'));
        l.Add(Bc("bc_fx_trail", 27, 'm')); l.Add(Bc("bc_fx_dust", 38, 'm'));
        l.Add(Bc("bc_fx_whip", 55, 'm')); l.Add(Bc("bc_fx_snare", 57, 'm'));
        l.Add(Bc("bc_fx_slime", 66, 'm')); l.Add(Bc("bc_fx_puddle", 67, 'm'));
        l.Add(Bc("bc_fx_puddlebig", 68, 'm')); l.Add(Bc("bc_fx_splash", 69, 'm'));
        l.Add(Bc("bc_fx_mudcloud", 83, 'm')); l.Add(Bc("bc_fx_mudburst", 84, 'm'));
        return l;
    }

    public static string BogSlice()
    {
        return Slice("BogCrawler", BogFrames());
    }

    private static List<Clip> BogClips()
    {
        float b = BogBase; List<Clip> l = new List<Clip>();
        l.Add(C("bc_Idle", 7f, true, b, N("bc_idle_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("bc_Run", 12f, true, b, N("bc_run_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("bc_Walk", 9f, true, b, N("bc_run_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("bc_Claw", 12f, false, b, N("bc_claw_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("bc_Lunge", 9f, false, b, N("bc_lunge_", 0, 1, 2, 3, 4)));
        l.Add(C("bc_Dive", 9f, false, b, N("bc_dive_", 0, 1, 2, 3, 4)));
        l.Add(C("bc_Reappear", 11f, false, b, N("bc_rise_", 0, 1, 2, 3, 4, 5, 6)));
        l.Add(C("bc_Roar", 8f, false, b, N("bc_roar_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("bc_Hurt", 12f, false, b, N("bc_hurt_", 0, 1, 2, 3, 4)));
        l.Add(C("bc_Death", 7f, false, b, N("bc_death_", 0, 1, 2, 3, 4, 5)));
        return l;
    }

    public static string BogBuild()
    {
        string r = Build("BogCrawler", BogClips());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return r;
    }

    public static string BogPrefab()
    {
        string sheet = "BogCrawler";
        Dictionary<string, Sprite> sp = Load(sheet);
        EnsureFolder(PrefabDir(sheet).TrimEnd('/'));
        string path = PrefabDir(sheet) + sheet + ".prefab";

        GameObject root = new GameObject(sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.mass = 8f;
        rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D cap = root.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Horizontal;
        cap.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");
        cap.size = new Vector2(3.6f, 2.4f);
        cap.offset = new Vector2(0f, 1.2f);

        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localScale = new Vector3(BogBase, BogBase, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, "bc_idle_0");
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir(sheet) + sheet + ".controller");

        GraveEnemyAI ai = root.AddComponent<GraveEnemyAI>();
        ai.kind = GraveEnemyAI.Kind.Crawler;
        ai.animator = an;
        ai.sprite = sr;
        ai.bigScale = 1f;
        ai.maxHealth = 95f; ai.detectionRange = 13f; ai.moveSpeed = 3.0f; ai.attackRange = 3.2f; ai.attackCooldown = 1.4f;

        ai.bClaw1 = One(sp, "bc_fx_claw1"); ai.bClaw2 = One(sp, "bc_fx_claw2");
        ai.bVineSpikes = One(sp, "bc_fx_spikes"); ai.bVineGrab = One(sp, "bc_fx_grab");
        ai.bTrail = One(sp, "bc_fx_trail"); ai.bDust = One(sp, "bc_fx_dust");
        ai.bWhip = One(sp, "bc_fx_whip"); ai.bSnare = One(sp, "bc_fx_snare");
        ai.bSlime = One(sp, "bc_fx_slime"); ai.bPuddle = One(sp, "bc_fx_puddle");
        ai.bPuddleBig = One(sp, "bc_fx_puddlebig"); ai.bSplash = One(sp, "bc_fx_splash");
        ai.bMudCloud = One(sp, "bc_fx_mudcloud"); ai.bMudBurst = One(sp, "bc_fx_mudburst");
        ai.bBlood = One(sp, "bc_fx_splash"); ai.bMoss = One(sp, "bc_fx_dust"); ai.bEyes = One(sp, "bc_fx_splash");
        ai.fxHitSpark = One(sp, "bc_fx_splash");

        root.AddComponent<EnemyHealthBar>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return "prefab " + path + " saved=" + (saved != null);
    }
}
