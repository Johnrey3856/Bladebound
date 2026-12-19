using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// SCARAB BRUTE BUILDER
//
//   Tools > Scarab Brute > Build Assets
//
// Creates, in Assets/Bladebound/Enemies/ScarabBrute:
//   - one animation clip per action (idle, walk, bite, charge, slam, death)
//     made from the frames of "Scarab Brute.png" at the right speeds
//   - the animator that switches between them
//   - the Scarab Brute prefab
// Safe to run again: it rebuilds them.
// =============================================================

public static class ScarabBruteBuilder
{
    private const string SheetPath = "Assets/Bladebound/Enemies/Scarab Brute.png";
    private const string Folder = "Assets/Bladebound/Enemies/ScarabBrute";

    private static Dictionary<string, Sprite> sprites;

    [MenuItem("Tools/Scarab Brute/Build Assets")]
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

        if (sprites.Count < 45)
            return "The Scarab Brute sheet is not sliced (found " + sprites.Count + " sprites).";

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Bladebound/Enemies", "ScarabBrute");

        // ----- the animation clips -----
        AnimationClip idle = MakeClip("Idle", "Brute_Idle_", 6, 8f, true);
        AnimationClip walk = MakeClip("Walk", "Brute_Walk_", 9, 12f, true);
        AnimationClip bite = MakeClip("MandibleBite", "Brute_Attack_", 6, 12f, false);
        AnimationClip charge = MakeClip("Charge", "Brute_Charge_", 8, 10f, false);
        AnimationClip slam = MakeClip("GroundSlam", "Brute_Slam_", 8, 10f, false);
        AnimationClip death = MakeClip("Death", "Brute_Death_", 8, 10f, false);

        log.AppendLine("clips: idle " + idle.length.ToString("0.00") + "s, walk " + walk.length.ToString("0.00") + "s, bite " + bite.length.ToString("0.00") + "s, charge " + charge.length.ToString("0.00") + "s, slam " + slam.length.ToString("0.00") + "s, death " + death.length.ToString("0.00") + "s");

        // ----- the animator -----
        string controllerPath = Folder + "/ScarabBrute.controller";
        AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Charge", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Slam", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Idle", new Vector3(250, 0, 0));
        AnimatorState sWalk = sm.AddState("Walk", new Vector3(250, 90, 0));
        AnimatorState sBite = sm.AddState("Mandible Bite", new Vector3(520, -60, 0));
        AnimatorState sCharge = sm.AddState("Charge", new Vector3(520, 30, 0));
        AnimatorState sSlam = sm.AddState("Ground Slam", new Vector3(520, 120, 0));
        AnimatorState sDeath = sm.AddState("Death", new Vector3(520, 210, 0));

        sIdle.motion = idle;
        sWalk.motion = walk;
        sBite.motion = bite;
        sCharge.motion = charge;
        sSlam.motion = slam;
        sDeath.motion = death;

        sm.defaultState = sIdle;

        AnimatorStateTransition toWalk = sIdle.AddTransition(sWalk);
        toWalk.hasExitTime = false; toWalk.duration = 0.05f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walk");

        AnimatorStateTransition toIdle = sWalk.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.05f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walk");

        AddAttack(sm, sBite, sIdle, "Attack");
        AddAttack(sm, sCharge, sIdle, "Charge");
        AddAttack(sm, sSlam, sIdle, "Slam");

        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(sDeath);
        toDeath.hasExitTime = false; toDeath.duration = 0f; toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);

        // ----- the prefab -----
        GameObject prefab = MakePrefab(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine("animator: ScarabBrute.controller (Idle, Walk, Mandible Bite, Charge, Ground Slam, Death)");
        log.AppendLine("prefab: " + AssetDatabase.GetAssetPath(prefab));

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
        string path = Folder + "/Brute_" + clipName + ".anim";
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

        AssetDatabase.CreateAsset(clip, path);

        return clip;
    }

    private static GameObject MakePrefab(AnimatorController controller)
    {
        GameObject go = new GameObject("Scarab Brute");
        go.transform.localScale = new Vector3(1.3f, 1.3f, 1f);       // about 2.2 wide and 1.4 tall: smaller than the warrior (1.9 tall)
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the pictures have their pivot at the feet, so the beetle stands exactly on the ground
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Brute_Idle_0"];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // a solid, wide body the sword can hit
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.45f, 0.95f);
        box.offset = new Vector2(0f, 0.48f);

        ScarabBruteAI ai = go.AddComponent<ScarabBruteAI>();
        ai.animator = animator;
        ai.spriteRenderer = sr;

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/ScarabBrute.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
