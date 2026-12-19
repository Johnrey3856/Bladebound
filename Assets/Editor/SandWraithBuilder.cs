using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// SAND WRAITH BUILDER
//
//   Tools > Sand Wraith > Build Assets
//
// Creates, in Assets/Bladebound/Enemies/SandWraith:
//   - one animation clip per action (idle, float, cast, burst, dash, death)
//     made from the frames of "Sand Wraith.png" at the right speeds
//   - the animator that switches between them
//   - the Sand Wraith prefab and the Sand Bolt prefab
// Safe to run again: it rebuilds them.
// =============================================================

public static class SandWraithBuilder
{
    private const string SheetPath = "Assets/Bladebound/Enemies/Sand Wraith.png";
    private const string Folder = "Assets/Bladebound/Enemies/SandWraith";

    private static Dictionary<string, Sprite> sprites;

    [MenuItem("Tools/Sand Wraith/Build Assets")]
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

        if (sprites.Count < 50)
            return "The Sand Wraith sheet is not sliced (found " + sprites.Count + " sprites).";

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Bladebound/Enemies", "SandWraith");

        // ----- the animation clips -----
        AnimationClip idle = MakeClip("Idle", "Wraith_Idle_", 6, 8f, true);
        AnimationClip move = MakeClip("Float", "Wraith_Move_", 6, 10f, true);
        AnimationClip cast = MakeClip("SandBoltCast", "Wraith_Cast_", 7, 12f, false);
        AnimationClip burst = MakeClip("SandstormBurst", "Wraith_Burst_", 6, 10f, false);
        AnimationClip dash = MakeClip("PhantomDash", "Wraith_Dash_", 6, 14f, false);
        AnimationClip death = MakeClip("Death", "Wraith_Death_", 9, 10f, false);

        log.AppendLine("clips: idle " + idle.length.ToString("0.00") + "s, float " + move.length.ToString("0.00") + "s, cast " + cast.length.ToString("0.00") + "s, burst " + burst.length.ToString("0.00") + "s, dash " + dash.length.ToString("0.00") + "s, death " + death.length.ToString("0.00") + "s");

        // ----- the animator -----
        string controllerPath = Folder + "/SandWraith.controller";
        AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Move", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Cast", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Burst", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Idle", new Vector3(250, 0, 0));
        AnimatorState sMove = sm.AddState("Float", new Vector3(250, 90, 0));
        AnimatorState sCast = sm.AddState("Sand Bolt Cast", new Vector3(520, -60, 0));
        AnimatorState sBurst = sm.AddState("Sandstorm Burst", new Vector3(520, 30, 0));
        AnimatorState sDash = sm.AddState("Phantom Dash", new Vector3(520, 120, 0));
        AnimatorState sDeath = sm.AddState("Death", new Vector3(520, 210, 0));

        sIdle.motion = idle;
        sMove.motion = move;
        sCast.motion = cast;
        sBurst.motion = burst;
        sDash.motion = dash;
        sDeath.motion = death;

        sm.defaultState = sIdle;

        // idle <-> float
        AnimatorStateTransition toMove = sIdle.AddTransition(sMove);
        toMove.hasExitTime = false; toMove.duration = 0.05f;
        toMove.AddCondition(AnimatorConditionMode.If, 0f, "Move");

        AnimatorStateTransition toIdle = sMove.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.05f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Move");

        // the attacks: from anywhere, and back to idle when the clip ends
        AddAttack(sm, sCast, sIdle, "Cast");
        AddAttack(sm, sBurst, sIdle, "Burst");
        AddAttack(sm, sDash, sIdle, "Dash");

        // death: from anywhere, and it stays on its last frame
        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(sDeath);
        toDeath.hasExitTime = false; toDeath.duration = 0f; toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);

        // ----- the sand bolt prefab -----
        GameObject boltPrefab = MakeBoltPrefab();

        // ----- the wraith prefab -----
        GameObject wraithPrefab = MakeWraithPrefab(controller, boltPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine("animator: SandWraith.controller (Idle, Float, Sand Bolt Cast, Sandstorm Burst, Phantom Dash, Death)");
        log.AppendLine("prefabs: " + AssetDatabase.GetAssetPath(wraithPrefab) + " and " + AssetDatabase.GetAssetPath(boltPrefab));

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

    private static AnimationClip MakeClip(string clipName, string framePrefix, int count, float fps, bool loop)
    {
        string path = Folder + "/Wraith_" + clipName + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        clip.frameRate = fps;

        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[count];

        for (int i = 0; i < count; i++)
        {
            keys[i] = new ObjectReferenceKeyframe();
            keys[i].time = i / fps;
            keys[i].value = sprites[framePrefix + i];
        }

        EditorCurveBinding binding = new EditorCurveBinding();
        binding.type = typeof(SpriteRenderer);
        binding.path = "";
        binding.propertyName = "m_Sprite";

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        // a clip lasts as long as all its frames (the last frame is shown for one frame time)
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

    private static GameObject MakeBoltPrefab()
    {
        GameObject go = new GameObject("Sand Wraith Bolt");
        go.transform.localScale = new Vector3(2.0f, 2.0f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Wraith_Bolt_1"];
        sr.sortingOrder = 3;

        // the bolt forms, flies with its glowing tail, and flickers
        FrameAnimation anim = go.AddComponent<FrameAnimation>();
        anim.frames = Frames("Wraith_Bolt_", 0, 1, 2, 3, 2, 1);
        anim.fps = 12f;
        anim.loop = true;

        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.32f;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        go.AddComponent<SandWraithBolt>();

        string path = Folder + "/SandWraithBolt.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }

    private static GameObject MakeWraithPrefab(AnimatorController controller, GameObject boltPrefab)
    {
        GameObject go = new GameObject("Sand Wraith");
        go.transform.localScale = new Vector3(3.3f, 3.3f, 1f);   // the warrior is about 1.9 tall; the wraith is about 4.5
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Wraith_Idle_0"];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        // floats: no gravity (like the ghost)
        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.linearDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // a solid body the sword can hit (the hooded figure, not the wisps)
        CapsuleCollider2D capsule = go.AddComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.6f, 1.15f);
        capsule.offset = new Vector2(0f, 0f);

        SandWraithAI ai = go.AddComponent<SandWraithAI>();
        ai.animator = animator;
        ai.spriteRenderer = sr;
        ai.boltPrefab = boltPrefab;
        ai.stormFrames = Frames("Wraith_Storm_", 0, 1, 2, 3);
        ai.trailFrames = Frames("Wraith_Trail_", 0, 1, 2, 3);

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/SandWraith.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
