using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Lava Turtle and Lava Serpent (Level 8).
// Folders: Assets/Assets2/Enemies/<Name>/{Prefab,Animations,Sprites}
// Run order: LavaSlice -> LavaBuild -> LavaPrefabs
public static partial class GraveEnemyBuilder
{
    private const float TurtleBase = 3.8f;
    private const float SerpentBase = 4.0f;
    private static Dictionary<string, List<int[]>> lavaComps = new Dictionary<string, List<int[]>>();

    private static int[] LavaBox(string sheet, int id)
    {
        if (!lavaComps.ContainsKey(sheet)) lavaComps[sheet] = MushroomTools.Comps(SkyEnemyTools.SheetPath(sheet));
        return lavaComps[sheet][id];
    }

    private static F Lv(string sheet, string n, int id, char piv)
    {
        int[] c = LavaBox(sheet, id);
        return Rc(n, c[0], c[1], c[0] + c[2], c[1] + c[3], piv);
    }

    private static void LvIds(List<F> l, string sheet, string prefix, char piv, params int[] ids)
    {
        for (int i = 0; i < ids.Length; i++) l.Add(Lv(sheet, prefix + i, ids[i], piv));
    }

    // cut one wide component into equal frames
    private static void LvSplit(List<F> l, string sheet, string prefix, int startIndex, int id, int parts, char piv)
    {
        int[] c = LavaBox(sheet, id);
        for (int i = 0; i < parts; i++)
        {
            int x0 = c[0] + (c[2] * i) / parts;
            int x1 = c[0] + (c[2] * (i + 1)) / parts;
            l.Add(Rc(prefix + (startIndex + i), x0, c[1], x1, c[1] + c[3], piv));
        }
    }

    private const string LavaRects = "lt_bite_0:16,340,162,429;lt_bite_1:171,343,342,429;lt_bite_2:348,341,501,429;lt_bite_3:510,341,656,428;lt_bite_4:664,344,796,429;lt_bite_5:805,339,943,429;lt_death_0:528,787,644,861;lt_death_1:654,795,765,864;lt_death_2:777,808,894,860;lt_death_3:907,808,1021,861;lt_death_4:1033,817,1137,869;lt_death_5:1139,815,1261,869;lt_death_6:1271,808,1413,864;lt_death_7:1426,811,1519,864;lt_fx_bite:950,342,1059,425;lt_fx_bite2:1132,347,1288,425;lt_fx_burst:358,929,497,1001;lt_fx_crack:525,940,692,995;lt_fx_debris:171,936,328,1001;lt_fx_dust1:973,930,1029,995;lt_fx_dust2:1034,949,1100,995;lt_fx_fire:1127,932,1211,968;lt_fx_fire2:1231,940,1283,963;lt_fx_glow_0:1325,939,1362,981;lt_fx_glow_1:1374,938,1411,981;lt_fx_glow_2:1422,938,1459,981;lt_fx_glow_3:1470,938,1508,981;lt_fx_magma:14,926,156,1005;lt_fx_quake1:1123,660,1219,734;lt_fx_quake2:1125,658,1519,733;lt_fx_trail1:1143,473,1282,578;lt_fx_trail2:1156,501,1516,577;lt_fx_wave:720,945,952,981;lt_hurt_0:16,785,144,857;lt_hurt_1:171,782,302,858;lt_hurt_2:317,791,450,864;lt_idle_0:16,45,167,142;lt_idle_1:172,45,309,141;lt_idle_2:315,45,452,140;lt_idle_3:457,44,592,140;lt_idle_4:597,44,732,141;lt_idle_5:734,45,874,141;lt_quake_0:16,632,132,735;lt_quake_1:151,632,270,736;lt_quake_2:282,634,401,736;lt_quake_3:416,640,536,736;lt_quake_4:548,648,668,736;lt_quake_5:680,650,801,736;lt_quake_6:813,661,935,735;lt_quake_7:949,666,1098,735;lt_rush_0:17,495,154,575;lt_rush_1:163,497,311,574;lt_rush_2:314,498,450,574;lt_rush_3:450,499,586,574;lt_rush_4:586,503,723,575;lt_rush_5:723,504,859,574;lt_rush_6:859,503,995,574;lt_rush_7:995,500,1132,575;lt_walk_0:17,198,146,283;lt_walk_1:145,197,269,283;lt_walk_2:268,198,390,285;lt_walk_3:391,198,514,286;lt_walk_4:513,198,639,286;lt_walk_5:639,200,765,286;lt_walk_6:768,198,896,287;lt_walk_7:896,201,1029,286;ls_death_0:891,596,962,711;ls_death_1:974,609,1043,712;ls_death_2:1052,629,1139,713;ls_death_3:1134,644,1211,713;ls_death_4:1211,659,1288,713;ls_death_5:1288,656,1365,713;ls_death_6:1365,667,1442,714;ls_death_7:1442,663,1520,714;ls_fx_ball_0:32,810,77,840;ls_fx_ball_1:88,811,133,838;ls_fx_ball_2:143,812,187,836;ls_fx_ball_3:199,814,246,836;ls_fx_ball_4:256,805,328,838;ls_fx_ballbig:339,798,406,846;ls_fx_boom_0:434,815,494,859;ls_fx_boom_1:499,801,562,861;ls_fx_boom_2:571,794,641,862;ls_fx_boom_3:650,790,721,863;ls_fx_boom_4:725,801,791,862;ls_fx_boom_5:799,812,858,862;ls_fx_debris:372,937,440,994;ls_fx_debris2:528,938,604,992;ls_fx_embers:885,805,1240,853;ls_hurt_0:607,622,665,714;ls_hurt_1:673,619,729,714;ls_hurt_2:739,624,792,715;ls_hurt_3:800,610,850,714;ls_idle_0:418,66,510,200;ls_idle_1:525,68,612,200;ls_idle_2:626,68,714,200;ls_idle_3:730,67,816,200;ls_idle_4:829,68,916,200;ls_idle_5:929,68,1016,200;ls_idle_6:1029,67,1115,200;ls_idle_7:1126,65,1216,200;ls_lunge_0:710,424,852,499;ls_lunge_1:852,444,995,499;ls_lunge_2:995,444,1138,499;ls_lunge_3:1146,444,1242,507;ls_lunge_4:1229,444,1344,509;ls_lunge_5:1338,442,1448,507;ls_lunge_6:1450,449,1520,514;ls_prep_0:24,418,115,528;ls_prep_1:136,418,227,528;ls_prep_2:239,421,347,528;ls_prep_3:367,416,469,530;ls_prep_4:480,414,577,528;ls_prep_5:592,414,682,531;ls_spit_0:20,614,117,713;ls_spit_1:117,614,215,713;ls_spit_2:215,625,312,713;ls_spit_3:312,615,410,714;ls_spit_4:410,616,508,714;ls_spit_5:506,632,571,714;ls_walk_0:24,288,143,340;ls_walk_1:158,290,285,342;ls_walk_2:301,289,422,342;ls_walk_3:437,290,602,345;ls_walk_4:598,283,767,344;ls_walk_5:758,282,927,344;ls_walk_6:927,281,1096,343;ls_walk_7:1078,286,1224,343;ls_walk_8:1224,292,1370,345;ls_walk_9:1370,293,1517,347;";

    // frame rectangles measured on the cleaned sheets (x0,yTop,x1,yBottom)
    private static List<F> LavaFrames(string prefix)
    {
        List<F> l = new List<F>();
        foreach (string e in LavaRects.Split(';'))
        {
            if (!e.StartsWith(prefix)) continue;
            int c = e.IndexOf(':');
            string name = e.Substring(0, c);
            string[] v = e.Substring(c + 1).Split(',');
            l.Add(Rc(name, int.Parse(v[0]), int.Parse(v[1]), int.Parse(v[2]), int.Parse(v[3]), name.Contains("_fx_") ? 'm' : 'f'));
        }
        return l;
    }

    private static List<F> TurtleFrames() { return LavaFrames("lt_"); }
    private static List<F> SerpentFrames() { return LavaFrames("ls_"); }

    public static string LavaSlice()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Slice("LavaTurtle", TurtleFrames()));
        sb.AppendLine(Slice("LavaSerpent", SerpentFrames()));
        return sb.ToString();
    }

    private static string[] LvJoin(params string[][] parts)
    {
        List<string> l = new List<string>();
        foreach (string[] p in parts) l.AddRange(p);
        return l.ToArray();
    }

    private static List<Clip> TurtleClips()
    {
        float b = TurtleBase; List<Clip> l = new List<Clip>();
        l.Add(C("lt_Idle", 6f, true, b, N("lt_idle_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("lt_Walk", 8f, true, b, N("lt_walk_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("lt_Run", 10f, true, b, N("lt_walk_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("lt_Bite", 11f, false, b, N("lt_bite_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("lt_Rush", 10f, false, b, N("lt_rush_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("lt_Quake", 8f, false, b, N("lt_quake_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("lt_Hurt", 12f, false, b, N("lt_hurt_", 0, 1, 2)));
        l.Add(C("lt_Death", 8f, false, b, N("lt_death_", 0, 1, 2, 3, 4, 5, 6, 7)));
        return l;
    }

    private static List<Clip> SerpentClips()
    {
        float b = SerpentBase; List<Clip> l = new List<Clip>();
        l.Add(C("ls_Idle", 8f, true, b, N("ls_idle_", 0, 1, 2, 3, 4, 5, 6, 7)));
        l.Add(C("ls_Walk", 12f, true, b, N("ls_walk_", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)));
        l.Add(C("ls_Run", 16f, true, b, N("ls_walk_", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9)));
        l.Add(C("ls_Lunge", 12f, false, b, LvJoin(N("ls_prep_", 0, 1, 2, 3, 4, 5), N("ls_lunge_", 0, 1, 2, 3, 4, 5, 6))));
        l.Add(C("ls_Spit", 9f, false, b, N("ls_spit_", 0, 1, 2, 3, 4, 5)));
        l.Add(C("ls_Hurt", 12f, false, b, N("ls_hurt_", 0, 1, 2, 3)));
        l.Add(C("ls_Death", 8f, false, b, N("ls_death_", 0, 1, 2, 3, 4, 5, 6, 7)));
        return l;
    }

    public static string LavaBuild()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(Build("LavaTurtle", TurtleClips()));
        sb.AppendLine(Build("LavaSerpent", SerpentClips()));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    public static string LavaPrefabs()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine(LavaPrefab("LavaTurtle", GraveEnemyAI.Kind.Turtle));
        sb.AppendLine(LavaPrefab("LavaSerpent", GraveEnemyAI.Kind.Serpent));
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static Sprite[] LvSet(Dictionary<string, Sprite> sp, string prefix, int count)
    {
        Sprite[] a = new Sprite[count];
        for (int i = 0; i < count; i++) a[i] = One(sp, prefix + i);
        return a;
    }

    private static string LavaPrefab(string sheet, GraveEnemyAI.Kind kind)
    {
        Dictionary<string, Sprite> sp = Load(sheet);
        EnsureFolder(PrefabDir(sheet).TrimEnd('/'));
        string path = PrefabDir(sheet) + sheet + ".prefab";
        bool turtle = kind == GraveEnemyAI.Kind.Turtle;

        GameObject root = new GameObject(sheet);
        root.tag = "Enemy";
        root.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.mass = turtle ? 16f : 7f;
        rb.linearDamping = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D cap = root.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Horizontal;
        cap.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Assets2/Ignivar/Prefab/IgnivarBody.physicsMaterial2D");
        if (turtle) { cap.size = new Vector2(4.8f, 3.3f); cap.offset = new Vector2(0f, 1.65f); }
        else { cap.size = new Vector2(3.6f, 3.2f); cap.offset = new Vector2(0f, 1.6f); }

        float baseScale = turtle ? TurtleBase : SerpentBase;
        GameObject gfx = new GameObject("Graphics");
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        SpriteRenderer sr = gfx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;
        sr.sprite = One(sp, turtle ? "lt_idle_0" : "ls_idle_0");
        Animator an = gfx.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir(sheet) + sheet + ".controller");

        GraveEnemyAI ai = root.AddComponent<GraveEnemyAI>();
        ai.kind = kind;
        ai.animator = an;
        ai.sprite = sr;
        ai.bigScale = 1f;

        if (turtle)
        {
            ai.maxHealth = 160f; ai.detectionRange = 12f; ai.moveSpeed = 2.0f; ai.attackRange = 3.8f; ai.attackCooldown = 1.7f;
            ai.lBite = One(sp, "lt_fx_bite"); ai.lBiteB = One(sp, "lt_fx_bite2");
            ai.lTrailA = One(sp, "lt_fx_trail1"); ai.lTrailB = One(sp, "lt_fx_trail2");
            ai.lQuakeA = One(sp, "lt_fx_quake1"); ai.lQuakeB = One(sp, "lt_fx_quake2");
            ai.lMagma = One(sp, "lt_fx_magma"); ai.lDebris = One(sp, "lt_fx_debris");
            ai.lBurst = One(sp, "lt_fx_burst"); ai.lCrack = One(sp, "lt_fx_crack"); ai.lWave = One(sp, "lt_fx_wave");
            ai.lDustA = One(sp, "lt_fx_dust1"); ai.lDustB = One(sp, "lt_fx_dust2");
            ai.lFire = One(sp, "lt_fx_fire");
            ai.lGlow = LvSet(sp, "lt_fx_glow_", 4);
            ai.fxHitSpark = One(sp, "lt_fx_burst");
        }
        else
        {
            ai.maxHealth = 85f; ai.detectionRange = 14f; ai.moveSpeed = 3.6f; ai.attackRange = 3.6f; ai.attackCooldown = 1.3f;
            ai.sBall = LvSet(sp, "ls_fx_ball_", 5);
            ai.sBoom = LvSet(sp, "ls_fx_boom_", 6);
            ai.lDebris = One(sp, "ls_fx_debris"); ai.lDebrisB = One(sp, "ls_fx_debris2");
            ai.lMagma = One(sp, "ls_fx_embers");
            ai.fxHitSpark = One(sp, "ls_fx_boom_0");
        }

        root.AddComponent<EnemyHealthBar>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return "prefab " + path + " saved=" + (saved != null);
    }
}
