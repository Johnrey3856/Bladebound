using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// TOXIC TOAD BUILDER
//
//   Tools > Toxic Toad > Build Assets
//
// Creates, in Assets/Bladebound/Enemies/ToxicToad:
//   - one animation clip per action (idle, hop, notice, spit, leap up,
//     leap landing, splash, death) made from the frames of
//     "Toxic Toad.png" at the right speeds
//   - the animator that switches between them
//   - the Toxic Toad prefab and the Toxic Spit prefab
// Safe to run again: it rebuilds them.
// =============================================================

public static class ToxicToadBuilder
{
    private const string SheetPath = "Assets/Bladebound/Enemies/Toxic Toad.png";
    private const string Folder = "Assets/Bladebound/Enemies/ToxicToad";

    private static Dictionary<string, Sprite> sprites;

    [MenuItem("Tools/Toxic Toad/Build Assets")]
    public static void BuildMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        System.Text.StringBuilder log = new System.Text.StringBuilder();

        sprites = new Dictionary<string, Sprite>();

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(SheetPath))
        {
            Sprite s = o as Sprite;

            if (s != null)
                sprites[s.name] = s;
        }

        if (sprites.Count < 60)
            return "The Toxic Toad sheet is not sliced (found " + sprites.Count + " sprites).";

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Bladebound/Enemies", "ToxicToad");

        // ----- the animation clips -----
        AnimationClip idle = MakeClip("Idle", "Toad_Idle_", 0, 7, 8f, true);
        AnimationClip run = MakeClip("Hop", "Toad_Run_", 0, 6, 12f, true);
        AnimationClip prepare = MakeClip("Notice", "Toad_Prepare_", 0, 4, 10f, false);
        AnimationClip spit = MakeClip("ToxicSpit", "Toad_Spit_", 0, 6, 10f, false);
        AnimationClip leapUp = MakeClip("PoisonLeap", "Toad_Leap_", 0, 5, 12f, false);       // crouch, launch, in the air
        AnimationClip leapLand = MakeClip("PoisonLeapLanding", "Toad_Leap_", 5, 3, 12f, false); // touching down, in the puddle
        AnimationClip splash = MakeClip("ToxicSplash", "Toad_Splash_", 0, 8, 10f, false);
        AnimationClip death = MakeClip("Death", "Toad_Death_", 0, 7, 10f, false);

        log.AppendLine("clips: idle " + idle.length.ToString("0.00") + "s, hop " + run.length.ToString("0.00") + "s, notice " + prepare.length.ToString("0.00") + "s, spit " + spit.length.ToString("0.00") + "s, leap " + leapUp.length.ToString("0.00") + "s + landing " + leapLand.length.ToString("0.00") + "s, splash " + splash.length.ToString("0.00") + "s, death " + death.length.ToString("0.00") + "s");

        // ----- the animator -----
        string controllerPath = Folder + "/ToxicToad.controller";
        AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Run", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Prepare", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Spit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Leap", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Splash", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Idle", new Vector3(250, 0, 0));
        AnimatorState sRun = sm.AddState("Hop", new Vector3(250, 90, 0));
        AnimatorState sPrepare = sm.AddState("Notice", new Vector3(520, -90, 0));
        AnimatorState sSpit = sm.AddState("Toxic Spit", new Vector3(520, 0, 0));
        AnimatorState sLeap = sm.AddState("Poison Leap", new Vector3(520, 90, 0));
        AnimatorState sLand = sm.AddState("Poison Leap Landing", new Vector3(780, 90, 0));
        AnimatorState sSplash = sm.AddState("Toxic Splash", new Vector3(520, 180, 0));
        AnimatorState sDeath = sm.AddState("Death", new Vector3(520, 270, 0));

        sIdle.motion = idle;
        sRun.motion = run;
        sPrepare.motion = prepare;
        sSpit.motion = spit;
        sLeap.motion = leapUp;
        sLand.motion = leapLand;
        sSplash.motion = splash;
        sDeath.motion = death;

        sm.defaultState = sIdle;

        AnimatorStateTransition toRun = sIdle.AddTransition(sRun);
        toRun.hasExitTime = false; toRun.duration = 0.05f;
        toRun.AddCondition(AnimatorConditionMode.If, 0f, "Run");

        AnimatorStateTransition toIdle = sRun.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.05f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Run");

        AddAttack(sm, sPrepare, sIdle, "Prepare");
        AddAttack(sm, sSpit, sIdle, "Spit");
        AddAttack(sm, sSplash, sIdle, "Splash");

        // the leap: it stays in the air (the last frame) until the toad lands
        AnimatorStateTransition intoLeap = sm.AddAnyStateTransition(sLeap);
        intoLeap.hasExitTime = false; intoLeap.duration = 0f; intoLeap.canTransitionToSelf = false;
        intoLeap.AddCondition(AnimatorConditionMode.If, 0f, "Leap");

        AnimatorStateTransition touchDown = sLeap.AddTransition(sLand);
        touchDown.hasExitTime = false; touchDown.duration = 0f;
        touchDown.AddCondition(AnimatorConditionMode.If, 0f, "Land");

        AnimatorStateTransition afterLanding = sLand.AddTransition(sIdle);
        afterLanding.hasExitTime = true; afterLanding.exitTime = 1f; afterLanding.duration = 0f;

        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(sDeath);
        toDeath.hasExitTime = false; toDeath.duration = 0f; toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);

        // ----- the prefabs -----
        GameObject spitPrefab = MakeSpitPrefab();
        GameObject toadPrefab = MakeToadPrefab(controller, spitPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine("animator: ToxicToad.controller (Idle, Hop, Notice, Toxic Spit, Poison Leap, Poison Leap Landing, Toxic Splash, Death)");
        log.AppendLine("prefabs: " + AssetDatabase.GetAssetPath(toadPrefab) + " and " + AssetDatabase.GetAssetPath(spitPrefab));

        return log.ToString();
    }

    private static void AddAttack(AnimatorStateMachine sm, AnimatorState attack, AnimatorState back, string trigger)
    {
        AnimatorStateTransition into = sm.AddAnyStateTransition(attack);
        into.hasExitTime = false; into.duration = 0f; into.canTransitionToSelf = false;
        into.AddCondition(AnimatorConditionMode.If, 0f, trigger);

        AnimatorStateTransition outOf = attack.AddTransition(back);
        outOf.hasExitTime = true; outOf.exitTime = 1f; outOf.duration = 0f;
    }

    private static AnimationClip MakeClip(string clipName, string framePrefix, int first, int count, float fps, bool loop)
    {
        string path = Folder + "/Toad_" + clipName + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[count];

        for (int i = 0; i < count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe();
            keys[i].time = i / fps;
            keys[i].value = sprites[framePrefix + (first + i)];
        }

        EditorCurveBinding binding = new EditorCurveBinding();
        binding.type = typeof(SpriteRenderer);
        binding.path = "";
        binding.propertyName = "m_Sprite";

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);

        return clip;
    }

    private static Sprite[] Frames(string prefix, params int[] order)
    {
        Sprite[] result = new Sprite[order.Length];

        for (int i = 0; i < order.Length; i++)
            result[i] = sprites[prefix + order[i]];

        return result;
    }

    private static GameObject MakeSpitPrefab()
    {
        GameObject go = new GameObject("Toxic Spit");
        go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Toad_Bolt_0"];
        sr.sortingOrder = 3;

        // the glob wobbles as it flies
        FrameAnimation anim = go.AddComponent<FrameAnimation>();
        anim.frames = Frames("Toad_Bolt_", 0, 1, 1, 0, 1);
        anim.fps = 10f;
        anim.loop = true;

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.28f;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        go.AddComponent<ToxicSpitBolt>();

        string path = Folder + "/ToxicSpit.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }

    private static GameObject MakeToadPrefab(AnimatorController controller, GameObject spitPrefab)
    {
        GameObject go = new GameObject("Toxic Toad");
        go.transform.localScale = new Vector3(2.3f, 2.3f, 1f);       // about as tall as the warrior, and wider
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the pictures have their pivot at the feet, so the toad stands exactly on the ground
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Toad_Idle_0"];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // a solid body the sword can hit
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.95f, 0.7f);
        box.offset = new Vector2(0f, 0.38f);

        ToxicToadAI ai = go.AddComponent<ToxicToadAI>();
        ai.animator = animator;
        ai.spriteRenderer = sr;
        ai.spitPrefab = spitPrefab;
        ai.puddleFrames = Frames("Toad_FxPuddle_", 0, 1, 2);
        ai.splashFrames = Frames("Toad_FxSplash_", 0, 1, 2);
        ai.glowFrames = Frames("Toad_FxGlow_", 0, 1, 2);

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/ToxicToad.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
