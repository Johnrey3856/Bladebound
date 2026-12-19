using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every monster gets its sounds automatically: when an enemy's animator enters an
// attack / hurt / death state the matching sound plays, louder when the player is close.
// Which clip each monster uses is decided in EnemySfx.BuildProfiles().

public static class EnemySfx
{
    public class Rule
    {
        public string key; public SfxRole role; public float vol; public float pitch; public float maxLen;
        public Rule(string k, SfxRole r, float v, float p, float m = 0f) { key = k; role = r; vol = v; pitch = p; maxLen = m; }
    }

    public class Profile
    {
        public List<Rule> rules = new List<Rule>();
        public Rule hurt, death, fallback, ambient;
        public Profile Add(string k, SfxRole r, float v, float p, float m = 0f) { rules.Add(new Rule(k, r, v, p, m)); return this; }
        public Profile Hurt(SfxRole r, float v, float p, float m = 0f) { hurt = new Rule("hurt", r, v, p, m); return this; }
        public Profile Death(SfxRole r, float v, float p, float m = 0f) { death = new Rule("death", r, v, p, m); return this; }
        public Profile Fallback(SfxRole r, float v, float p, float m = 0f) { fallback = new Rule("fallback", r, v, p, m); return this; }
        public Profile Ambient(SfxRole r, float v, float p) { ambient = new Rule("ambient", r, v, p); return this; }
    }

    public const float MaxHearDistance = 30f;
    public static readonly List<string> Log = new List<string>();
    public static readonly HashSet<string> Seen = new HashSet<string>();

    private static EnemySfxLibrary library;
    private static AudioSource[] pool;
    private static int poolIndex;
    private static GameObject host;
    private static Transform listener;
    private static readonly float[] lastPlay = new float[16];
    // clips are long, so each role is cut to a length that suits an attack sound
    private static readonly float[] DefaultCap = { 1.7f, 1.2f, 2.0f, 1.2f, 1.2f, 1.5f, 3.0f, 2.5f, 1.6f, 2.2f, 1.5f, 2.5f, 2.2f, 1.1f, 1.6f, 1.6f };
    private static Dictionary<string, Profile> profiles;

    public static Dictionary<string, Profile> Profiles
    {
        get { if (profiles == null) BuildProfiles(); return profiles; }
    }

private static void BuildProfiles()
    {
        profiles = new Dictionary<string, Profile>();

        profiles["SlimeEnemyAI"] = new Profile().Add("attack", SfxRole.Bite, 0.7f, 1.3f)
            .Hurt(SfxRole.Bite, 0.6f, 1.7f).Death(SfxRole.Bite, 0.8f, 0.65f);

        profiles["SkeletonAI"] = new Profile().Add("attack", SfxRole.Slice, 0.8f, 0.9f)
            .Hurt(SfxRole.Bite, 0.5f, 1.3f).Death(SfxRole.Growl, 0.7f, 1.5f);

        profiles["GhostAI"] = new Profile().Add("dash", SfxRole.AirSpell, 0.8f, 1.3f).Add("attack", SfxRole.Screech, 0.8f, 1.0f)
            .Hurt(SfxRole.Screech, 0.5f, 1.5f).Death(SfxRole.Screech, 0.9f, 0.7f).Ambient(SfxRole.Screech, 0.22f, 1.25f);

        profiles["GoblinEnemy"] = new Profile().Add("attack", SfxRole.Slice, 0.9f, 1.15f)
            .Hurt(SfxRole.Bite, 0.6f, 1.5f).Death(SfxRole.Growl, 0.8f, 1.4f);

        profiles["SpiderAI"] = new Profile().Add("web", SfxRole.AirSpell, 0.7f, 1.5f).Add("pounce", SfxRole.SpiderAtk, 0.8f, 1.0f)
            .Fallback(SfxRole.SpiderAtk, 0.7f, 1.1f)
            .Hurt(SfxRole.Bite, 0.6f, 2.0f).Death(SfxRole.SpiderAtk, 0.8f, 0.7f);

        profiles["FrostWolfAI"] = new Profile().Add("bite", SfxRole.Bite, 0.8f, 0.75f).Add("howl", SfxRole.Growl, 0.8f, 1.3f, 1.8f)
            .Add("pounce", SfxRole.Scorpion, 0.7f, 1.1f).Fallback(SfxRole.Bite, 0.8f, 0.8f)
            .Hurt(SfxRole.Bite, 0.7f, 1.0f).Death(SfxRole.Growl, 0.9f, 1.1f);

        profiles["FrostFangAI"] = new Profile().Add("smash", SfxRole.Scorpion, 1f, 0.55f).Add("shockwave", SfxRole.MagicImpact, 1f, 0.6f)
            .Add("boulder", SfxRole.Roar, 0.9f, 0.8f).Add("icicle", SfxRole.SpellCast, 0.9f, 0.8f).Add("charge", SfxRole.Ambush, 0.8f, 0.8f)
            .Fallback(SfxRole.Growl, 0.8f, 0.7f)
            .Hurt(SfxRole.Growl, 0.6f, 1.1f).Death(SfxRole.Growl, 1f, 0.6f);

        profiles["FrostWitchAI"] = new Profile().Add("nova", SfxRole.MagicImpact, 0.8f, 1.4f).Add("trap", SfxRole.SpellCast, 0.7f, 1.0f)
            .Add("lance", SfxRole.AirSpell, 0.8f, 1.2f).Add("bolt", SfxRole.SpellCast, 0.7f, 1.4f)
            .Fallback(SfxRole.SpellCast, 0.7f, 1.2f)
            .Hurt(SfxRole.Screech, 0.5f, 1.7f).Death(SfxRole.Screech, 0.8f, 0.85f);

        profiles["SandWraithAI"] = new Profile().Add("bolt", SfxRole.SpellCast, 0.8f, 0.9f).Add("burst", SfxRole.MagicImpact, 0.9f, 0.8f)
            .Add("dash", SfxRole.AirSpell, 0.8f, 1.2f).Fallback(SfxRole.SpellCast, 0.7f, 1.0f)
            .Hurt(SfxRole.Screech, 0.5f, 1.2f).Death(SfxRole.Screech, 0.9f, 0.6f).Ambient(SfxRole.Screech, 0.2f, 0.8f);

        profiles["ScarabBruteAI"] = new Profile().Add("mandible", SfxRole.Scorpion, 0.9f, 0.75f).Add("charge", SfxRole.Ambush, 0.8f, 0.7f)
            .Add("slam", SfxRole.Growl, 0.9f, 0.6f).Fallback(SfxRole.Scorpion, 0.9f, 0.75f)
            .Hurt(SfxRole.Growl, 0.6f, 1.3f).Death(SfxRole.Growl, 1f, 0.8f);

        profiles["ToxicToadAI"] = new Profile().Add("spit", SfxRole.AirSpell, 0.7f, 1.7f).Add("splash", SfxRole.MagicImpact, 0.7f, 1.3f)
            .Add("leap", SfxRole.Ambush, 0.6f, 1.4f).Fallback(SfxRole.Bite, 0.7f, 0.8f)
            .Hurt(SfxRole.Bite, 0.7f, 0.9f).Death(SfxRole.Bite, 0.9f, 0.55f);

        profiles["VineStranglerAI"] = new Profile().Add("whip", SfxRole.Slice, 0.8f, 0.8f).Add("snare", SfxRole.SpiderAtk, 0.7f, 0.8f)
            .Add("grab", SfxRole.Scorpion, 0.7f, 0.7f).Fallback(SfxRole.Slice, 0.8f, 0.8f)
            .Hurt(SfxRole.Bite, 0.6f, 0.8f).Death(SfxRole.Growl, 0.8f, 0.6f);

        profiles["GraveEnemyAI"] = new Profile()
            .Add("claw", SfxRole.Scorpion, 0.9f, 0.95f).Add("slash", SfxRole.Slice, 0.8f, 0.9f).Add("heavy", SfxRole.Scorpion, 1f, 0.55f)
            .Add("lunge", SfxRole.Ambush, 0.7f, 1.0f).Add("dive", SfxRole.AirSpell, 0.8f, 0.8f).Add("pounce", SfxRole.SpiderAtk, 0.9f, 0.9f)
            .Add("roar", SfxRole.Growl, 0.9f, 1.0f, 2.2f).Add("bite", SfxRole.Bite, 0.8f, 0.8f).Add("rush", SfxRole.Ambush, 0.8f, 0.8f)
            .Add("spit", SfxRole.FireBeam, 0.7f, 1.3f, 1.2f).Add("quake", SfxRole.MagicImpact, 1f, 0.6f)
            .Add("bolt", SfxRole.SpellCast, 0.8f, 1.1f).Add("triple", SfxRole.MagicImpact, 0.8f, 1.2f).Add("drain", SfxRole.Electric, 0.8f, 0.8f)
            .Add("tele", SfxRole.AirSpell, 0.7f, 1.6f)
            .Add("burst", SfxRole.MagicImpact, 0.9f, 0.9f).Add("slam", SfxRole.Growl, 0.9f, 0.7f).Add("fist", SfxRole.Scorpion, 0.9f, 0.6f)
            .Fallback(SfxRole.Slice, 0.8f, 0.9f)
            .Hurt(SfxRole.Growl, 0.6f, 1.4f).Death(SfxRole.Growl, 1f, 0.8f);

        profiles["SkyEnemyAI"] = new Profile()
            .Add("claw", SfxRole.Scorpion, 0.8f, 1.2f).Add("pounce", SfxRole.Screech, 0.8f, 1.1f).Add("gust", SfxRole.AirSpell, 0.9f, 0.9f)
            .Add("slash", SfxRole.Slice, 0.8f, 1.2f).Add("dive", SfxRole.Screech, 0.9f, 1.3f).Add("thunder", SfxRole.Electric, 1f, 1.0f)
            .Add("bolt", SfxRole.SpellCast, 0.8f, 1.2f).Add("beam", SfxRole.Beam, 0.9f, 1.0f, 1.8f).Add("barrage", SfxRole.MagicImpact, 0.9f, 1.1f)
            .Add("barrier", SfxRole.AirSpell, 0.6f, 0.7f)
            .Fallback(SfxRole.Screech, 0.8f, 1.0f)
            .Hurt(SfxRole.Screech, 0.6f, 1.1f).Death(SfxRole.Screech, 1f, 0.75f).Ambient(SfxRole.Screech, 0.3f, 0.95f);

        profiles["IgnivarAI"] = new Profile().Add("slash", SfxRole.Slice, 1f, 0.6f).Add("fireball", SfxRole.FireBeam, 1f, 1.2f, 1.6f)
            .Add("eruption", SfxRole.MagicImpact, 1f, 0.6f).Add("meteor", SfxRole.Roar, 1f, 0.65f).Add("inferno", SfxRole.FireBeam, 1f, 0.9f, 2.6f)
            .Fallback(SfxRole.FireBeam, 0.9f, 1.0f, 1.5f)
            .Hurt(SfxRole.Growl, 0.7f, 0.7f).Death(SfxRole.Growl, 1f, 0.5f);

        profiles["MushroomEnemyAI"] = new Profile().Add("snap", SfxRole.Bite, 0.9f, 1.2f).Add("bite", SfxRole.Bite, 0.9f, 1.2f)
            .Add("spore", SfxRole.AirSpell, 0.7f, 1.2f).Add("slam", SfxRole.Growl, 0.9f, 0.75f)
            .Fallback(SfxRole.Growl, 0.7f, 0.8f)
            .Hurt(SfxRole.Bite, 0.6f, 0.85f).Death(SfxRole.Growl, 0.8f, 0.9f);

        profiles["CyberEnemyAI"] = new Profile().Add("double", SfxRole.Slice, 0.9f, 1.3f).Add("slash", SfxRole.Slice, 0.9f, 1.2f)
            .Add("dash", SfxRole.Ambush, 0.7f, 1.2f).Add("plasma", SfxRole.Laser, 0.7f, 1.0f).Add("burst", SfxRole.Laser, 0.8f, 1.3f)
            .Fallback(SfxRole.Laser, 0.7f, 1.0f)
            .Hurt(SfxRole.Robot, 0.6f, 1.3f, 0.5f).Death(SfxRole.Robot, 1f, 0.7f, 1.6f);
    }

    private static bool Ready()
    {
        if (library == null) library = Resources.Load<EnemySfxLibrary>("EnemySfxLibrary");
        if (library == null) return false;

        if (host == null)
        {
            host = new GameObject("Enemy SFX");
            Object.DontDestroyOnLoad(host);
            pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource a = host.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                pool[i] = a;
            }
            host.AddComponent<EnemySfxHost>();
        }
        return true;
    }

    public static float DistanceVolume(Vector3 pos)
    {
        if (listener == null)
        {
            PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) listener = pc.transform;
        }
        if (listener == null) return 1f;
        float d = Vector2.Distance(pos, listener.position);
        float t = 1f - Mathf.Clamp01(d / MaxHearDistance);
        return Mathf.Lerp(0.5f, 1f, t * t * (3f - 2f * t)) * (t > 0f ? 1f : 0f);
    }

    public static void Play(Rule r, Vector3 pos)
    {
        if (r == null) return;
        Play(r.role, pos, r.vol, r.pitch, r.maxLen);
    }

    public static void Play(SfxRole role, Vector3 pos, float vol = 1f, float pitch = 1f, float maxLen = 0f)
    {
        if (!Ready()) return;

        AudioClip clip = library.Get(role);
        if (clip == null) return;

        float v = vol * DistanceVolume(pos) * GameAudio.SfxVolume * 1.15f;
        if (Log.Count > 60) Log.RemoveAt(0);
        Log.Add(role + " v=" + v.ToString("0.00") + " dist=" + DistanceVolume(pos).ToString("0.00"));
        if (v < 0.02f) return;

        int ri = (int)role;
        if (Time.unscaledTime - lastPlay[ri] < 0.06f) return;
        lastPlay[ri] = Time.unscaledTime;

        AudioSource a = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;

        a.Stop();
        a.clip = clip;
        a.volume = Mathf.Clamp01(v);
        a.pitch = Mathf.Clamp(pitch * Random.Range(0.95f, 1.05f), 0.5f, 2f);
        a.loop = false;
        a.Play();

        if (maxLen <= 0f) maxLen = DefaultCap[ri];
        if (maxLen > 0f && maxLen < clip.length / Mathf.Max(0.5f, a.pitch) && EnemySfxHost.Instance != null)
            EnemySfxHost.Instance.StopAfter(a, maxLen);
    }
}

public class EnemySfxHost : MonoBehaviour
{
    public static EnemySfxHost Instance;
    private void Awake() { Instance = this; }

    public void StopAfter(AudioSource a, float seconds)
    {
        StartCoroutine(Fade(a, a.clip, seconds));
    }

    private IEnumerator Fade(AudioSource a, AudioClip clip, float seconds)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, seconds - 0.25f));
        float v0 = a.volume;
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (a.clip != clip || !a.isPlaying) yield break;
            a.volume = v0 * (1f - t / 0.25f);
            yield return null;
        }
        if (a.clip == clip) a.Stop();
    }
}

/// <summary>Watches every enemy's animator and plays its attack / hurt / death sound.</summary>
public class EnemySfxWatcher : MonoBehaviour
{
    private class Entry
    {
        public Animator anim;
        public EnemySfx.Profile profile;
        public int lastHash;
        public string lastName = "";
        public float lastTime;
        public float nextAmbient;
        public bool dead;
        public string ai = "";
        public float lastNorm;
        public int lastLoop;
    }

    private static readonly string[] Ignore =
    {
        "idle", "walk", "run", "move", "float", "fly", "hover", "hop", "notice", "recovery", "landing", "land", "reappear",
        "windup", "preparation", "enraged", "alert", "wake", "retreat", "guard", "effect", "trail", "aura", "crack", "spawn", "appear", "turn", "stand"
    };

    private readonly Dictionary<Animator, Entry> entries = new Dictionary<Animator, Entry>();
    private readonly HashSet<Animator> seen = new HashSet<Animator>();
    private float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindFirstObjectByType<EnemySfxWatcher>() != null) return;
        GameObject go = new GameObject("Enemy SFX Watcher");
        DontDestroyOnLoad(go);   // survive Start Menu -> Level (Boot only runs once, for the first scene)
        go.AddComponent<EnemySfxWatcher>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        entries.Clear();
        seen.Clear();
        nextScan = 0f;
    }

    private static string Clean(string s)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++)
            if (char.IsLetter(s[i])) sb.Append(char.ToLowerInvariant(s[i]));
        return sb.ToString();
    }

public static string Describe(string ai, string clipName)
    {
        EnemySfx.Profile p;
        if (!EnemySfx.Profiles.TryGetValue(ai, out p)) return "NOPROFILE";
        string n = Clean(clipName);
        if (n.Contains("effect")) return "effect-skip";
        if (n.Contains("death") || n.Contains("die")) return "death";
        if (n.Contains("hurt") || n.EndsWith("hit") || n.Contains("stagger")) return "hurt";
        for (int i = 0; i < Ignore.Length; i++) if (n.Contains(Ignore[i])) return "ignored(" + Ignore[i] + ")";
        for (int i = 0; i < p.rules.Count; i++) if (n.Contains(p.rules[i].key)) return "rule:" + p.rules[i].key + "->" + p.rules[i].role;
        return p.fallback != null ? "fallback->" + p.fallback.role : "NONE";
    }


private void Scan()
    {
        Animator[] all = FindObjectsByType<Animator>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Animator a = all[i];
            if (a == null || seen.Contains(a)) continue;
            seen.Add(a);

            EnemySfx.Profile p = null;
            string key = "";
            MonoBehaviour[] mbs = a.GetComponentsInParent<MonoBehaviour>(true);
            for (int k = 0; k < mbs.Length && p == null; k++)
            {
                if (mbs[k] == null) continue;
                if (EnemySfx.Profiles.TryGetValue(mbs[k].GetType().Name, out p)) key = mbs[k].GetType().Name;
            }
            if (p == null) continue;

            Entry e = new Entry();
            e.anim = a;
            e.profile = p;
            e.ai = key;
            e.nextAmbient = Time.time + Random.Range(3f, 9f);
            entries[a] = e;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.25f;
            Scan();
        }

        List<Animator> gone = null;
        foreach (KeyValuePair<Animator, Entry> kv in entries)
        {
            Entry e = kv.Value;
            if (e.anim == null) { if (gone == null) gone = new List<Animator>(); gone.Add(kv.Key); continue; }
            if (!e.anim.isActiveAndEnabled || e.anim.runtimeAnimatorController == null) continue;
            Step(e);
        }
        if (gone != null) for (int i = 0; i < gone.Count; i++) entries.Remove(gone[i]);
    }

private void Step(Entry e)
    {
        Animator a = e.anim;
        bool trans = a.IsInTransition(0);
        AnimatorStateInfo info = trans ? a.GetNextAnimatorStateInfo(0) : a.GetCurrentAnimatorStateInfo(0);
        int h = info.shortNameHash;
        float norm = info.normalizedTime;
        int loop = Mathf.FloorToInt(norm);

        // new state, or the same skill state started again (restarted or looped)
        bool again = h == e.lastHash && (norm < e.lastNorm - 0.3f || loop > e.lastLoop);
        e.lastNorm = norm;
        e.lastLoop = loop;

        if (h != e.lastHash || again)
        {
            e.lastHash = h;
            AnimatorClipInfo[] clips = trans ? a.GetNextAnimatorClipInfo(0) : a.GetCurrentAnimatorClipInfo(0);
            string name = clips != null && clips.Length > 0 && clips[0].clip != null ? clips[0].clip.name : "";
            OnState(e, Clean(name));
        }

        if (e.profile.ambient != null && !e.dead && Time.time >= e.nextAmbient)
        {
            e.nextAmbient = Time.time + Random.Range(7f, 14f);
            EnemySfx.Play(e.profile.ambient, a.transform.position);
        }
    }

    private void OnState(Entry e, string n)
    {
        if (string.IsNullOrEmpty(n) || n.Contains("effect")) return;
        Vector3 pos = e.anim.transform.position;
        if (Application.isEditor) EnemySfx.Seen.Add(e.ai + " " + n + " => " + Describe(e.ai, n));

        if (n.Contains("death") || n.Contains("die"))
        {
            if (!e.dead) { e.dead = true; EnemySfx.Play(e.profile.death, pos); }
            return;
        }

        if (n.Contains("hurt") || n.EndsWith("hit") || n.Contains("stagger"))
        {
            EnemySfx.Play(e.profile.hurt, pos);
            return;
        }

        for (int i = 0; i < Ignore.Length; i++)
            if (n.Contains(Ignore[i])) return;

        if (n == e.lastName && Time.time - e.lastTime < 0.3f) return;

        EnemySfx.Rule rule = null;
        for (int i = 0; i < e.profile.rules.Count; i++)
        {
            if (n.Contains(e.profile.rules[i].key)) { rule = e.profile.rules[i]; break; }
        }
        if (rule == null) rule = e.profile.fallback;
        if (rule == null) return;

        e.lastName = n;
        e.lastTime = Time.time;
        EnemySfx.Play(rule, pos);
    }
}
