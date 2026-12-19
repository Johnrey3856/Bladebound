using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// =============================================================
// VINE STRANGLER BUILDER
//
//   Tools > Vine Strangler > Build Assets
//
// Creates, in Assets/Bladebound/Enemies/VineStrangler:
//   - one animation clip per action (idle, walk, prepare, vine whip,
//     root snare, vine grab, death) made from the frames of
//     "Vine Strangler.png" at the right speeds
//   - the animator that switches between them
//   - the Vine Strangler prefab
// Safe to run again: it rebuilds them.
// =============================================================

public static class VineStranglerBuilder
{
    private const string SheetPath = "Assets/Bladebound/Enemies/Vine Strangler.png";
    private const string Folder = "Assets/Bladebound/Enemies/VineStrangler";

    private static Dictionary<string, Sprite> sprites;

    [MenuItem("Tools/Vine Strangler/Build Assets")]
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
            return "The Vine Strangler sheet is not sliced (found " + sprites.Count + " sprites).";

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Bladebound/Enemies", "VineStrangler");

        // ----- the animation clips -----
        AnimationClip idle = MakeClip("Idle", "Vine_Idle_", 6, 8f, true);
        AnimationClip walk = MakeClip("Walk", "Vine_Walk_", 5, 9f, true);
        AnimationClip prep = MakeClip("AttackPreparation", "Vine_Prep_", 6, 12f, false);
        AnimationClip whip = MakeClip("VineWhip", "Vine_Whip_", 6, 12f, false);
        AnimationClip snare = MakeClip("RootSnare", "Vine_Snare_", 4, 8f, false);
        AnimationClip grab = MakeClip("VineGrab", "Vine_Grab_", 6, 12f, false);
        AnimationClip death = MakeClip("Death", "Vine_Death_", 5, 8f, false);

        log.AppendLine("clips: idle " + idle.length.ToString("0.00") + "s, walk " + walk.length.ToString("0.00") + "s, prepare " + prep.length.ToString("0.00") + "s, whip " + whip.length.ToString("0.00") + "s, snare " + snare.length.ToString("0.00") + "s, grab " + grab.length.ToString("0.00") + "s, death " + death.length.ToString("0.00") + "s");

        // ----- the animator -----
        string controllerPath = Folder + "/VineStrangler.controller";
        AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Walk", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Prep", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Whip", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Snare", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Grab", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState sIdle = sm.AddState("Idle", new Vector3(250, 0, 0));
        AnimatorState sWalk = sm.AddState("Walk", new Vector3(250, 90, 0));
        AnimatorState sPrep = sm.AddState("Attack Preparation", new Vector3(520, -90, 0));
        AnimatorState sWhip = sm.AddState("Vine Whip", new Vector3(520, 0, 0));
        AnimatorState sSnare = sm.AddState("Root Snare", new Vector3(520, 90, 0));
        AnimatorState sGrab = sm.AddState("Vine Grab", new Vector3(520, 180, 0));
        AnimatorState sDeath = sm.AddState("Death", new Vector3(520, 270, 0));

        sIdle.motion = idle;
        sWalk.motion = walk;
        sPrep.motion = prep;
        sWhip.motion = whip;
        sSnare.motion = snare;
        sGrab.motion = grab;
        sDeath.motion = death;

        sm.defaultState = sIdle;

        AnimatorStateTransition toWalk = sIdle.AddTransition(sWalk);
        toWalk.hasExitTime = false; toWalk.duration = 0.05f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walk");

        AnimatorStateTransition toIdle = sWalk.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.05f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walk");

        AddAttack(sm, sPrep, sIdle, "Prep");
        AddAttack(sm, sWhip, sIdle, "Whip");
        AddAttack(sm, sSnare, sIdle, "Snare");
        AddAttack(sm, sGrab, sIdle, "Grab");

        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(sDeath);
        toDeath.hasExitTime = false; toDeath.duration = 0f; toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);

        // ----- the prefab -----
        GameObject prefab = MakePrefab(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine("animator: VineStrangler.controller (Idle, Walk, Attack Preparation, Vine Whip, Root Snare, Vine Grab, Death)");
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
        string path = Folder + "/Vine_" + clipName + ".anim";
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
        GameObject go = new GameObject("Vine Strangler");
        go.transform.localScale = new Vector3(2.3f, 2.3f, 1f);       // about 3.8 tall: much bigger than the warrior
        go.tag = "Enemy";
        go.layer = LayerMask.NameToLayer("Enemy");

        // the pictures have their pivot at the feet (on the body, even when a vine reaches out),
        // so the strangler stands exactly on the ground
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Vine_Idle_0"];
        sr.sortingOrder = 2;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // a solid body the sword can hit (the body only, never the long vine)
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.7f, 1.25f);
        box.offset = new Vector2(0f, 0.65f);

        VineStranglerAI ai = go.AddComponent<VineStranglerAI>();
        ai.animator = animator;
        ai.spriteRenderer = sr;
        ai.rootFrames = new Sprite[] { sprites["Vine_Root_0"], sprites["Vine_Root_1"] };
        ai.crackSprite = sprites["Vine_Crack"];
        ai.rootHoldSprite = sprites["Vine_RootHold"];
        ai.grabPullSprite = sprites["Vine_GrabPull"];

        go.AddComponent<EnemyHealthBar>();

        string path = Folder + "/VineStrangler.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        return prefab;
    }
}
