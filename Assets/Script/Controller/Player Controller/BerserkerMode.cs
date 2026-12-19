using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// =============================================================
// BERSERKER MODE  -  press R when the energy is full
//
// Every enemy the warrior kills drops a red energy orb that flies to him. 5 orbs fill the
// energy; then R unleashes the BERSERKER (Phase 2): the warrior turns into the red berserker
// (Berserker mode.png), hits much harder and moves faster for a while.
// =============================================================
public class BerserkerMode : MonoBehaviour
{
    [Header("Energy")]
    public int killsRequired = 5;

    [Header("Berserker")]
    public Key activateKey = Key.R;
    public float duration = 15f;
    public float damageMultiplier = 2f;
    public float moveSpeedMultiplier = 1f;
    [Tooltip("Seconds of immunity while the berserker awakens.")]
    public float awakenImmunity = 0.5f;

    public static BerserkerMode Instance;

    public static bool Active { get { return Instance != null && Instance.active; } }

    public static int Boost(int damage)
    {
        return Active ? Mathf.Max(1, Mathf.RoundToInt(damage * Instance.damageMultiplier)) : damage;
    }

    // called by EnemyDamage every time the player hits an enemy
    public static void NoteHit(Collider2D col)
    {
        if (Instance != null && col != null)
            Instance.Track(col);
    }

    public int Energy { get { return energy; } }
    public float TimeLeft { get { return timer; } }
    public float TotalTime { get { return duration; } }
    public float CollectPulse { get { return collectPulse; } }
    public float ReadyTime { get { return readyTime; } }
    public bool Ready { get { return energy >= killsRequired && !active; } }

    private int energy;
    private bool active;
    private float timer;

    private PlayerController controller;
    private PlayerHealth health;
    private PlayerGuard guard;
    private PlayerSpecialAttack special;
    private Animator animator;
    private SpriteRenderer sr;

    private RuntimeAnimatorController normalController;
    private float baseMoveSpeed, baseHit1, baseHit2, baseHit3;

    // ---------- kill tracking ----------
    private class Tracked
    {
        public GameObject go;
        public MonoBehaviour[] comps;
        public Vector3 lastPos;
        public float lastHit;
    }

    private readonly List<Tracked> tracked = new List<Tracked>();
    private readonly HashSet<int> counted = new HashSet<int>();

    private void Track(Collider2D col)
    {
        GameObject go = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;

        if (go == gameObject || go.transform.IsChildOf(transform))
            return;

        foreach (Tracked t in tracked)
        {
            if (t.go == go)
            {
                t.lastHit = Time.time;
                return;
            }
        }

        if (counted.Contains(go.GetInstanceID()))
            return;

        Tracked n = new Tracked();
        n.go = go;
        n.comps = go.GetComponentsInParent<MonoBehaviour>(true);
        n.lastPos = go.transform.position;
        n.lastHit = Time.time;
        tracked.Add(n);
    }

    // ---------- dead check (works for every enemy script) ----------
    private static readonly Dictionary<System.Type, List<MemberInfo>> deadMembers = new Dictionary<System.Type, List<MemberInfo>>();
    private static readonly Dictionary<System.Type, List<MemberInfo>> hpMembers = new Dictionary<System.Type, List<MemberInfo>>();
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Scan(System.Type type)
    {
        List<MemberInfo> dead = new List<MemberInfo>();
        List<MemberInfo> hp = new List<MemberInfo>();

        foreach (FieldInfo f in type.GetFields(Flags))
        {
            string n = f.Name.ToLowerInvariant();
            if (f.FieldType == typeof(bool) && (n.Contains("dead") || n.Contains("dying")) && !n.Contains("undead")) dead.Add(f);
            else if ((f.FieldType == typeof(int) || f.FieldType == typeof(float)) && IsHpName(n)) hp.Add(f);
        }

        foreach (PropertyInfo p in type.GetProperties(Flags))
        {
            if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
            string n = p.Name.ToLowerInvariant();
            if (p.PropertyType == typeof(bool) && (n.Contains("dead") || n.Contains("dying")) && !n.Contains("undead")) dead.Add(p);
            else if ((p.PropertyType == typeof(int) || p.PropertyType == typeof(float)) && IsHpName(n)) hp.Add(p);
        }

        foreach (MethodInfo m in type.GetMethods(Flags))
        {
            string n = m.Name.ToLowerInvariant();
            if (m.ReturnType == typeof(bool) && m.GetParameters().Length == 0 && (n == "isdead" || n == "isdying" || n == "isalive" && false)) dead.Add(m);
        }

        deadMembers[type] = dead;
        hpMembers[type] = hp;
    }

    private static bool IsHpName(string n)
    {
        return n == "health" || n == "currenthealth" || n == "hp" || n == "currenthp" || n == "hitpoints" || n == "currenthitpoints" || n == "curhealth";
    }

    private static bool IsDeadNow(Tracked t)
    {
        if (t.go == null)
            return true;

        if (!t.go.activeInHierarchy)
            return true;

        foreach (MonoBehaviour c in t.comps)
        {
            if (c == null)
                continue;

            System.Type type = c.GetType();

            if (!deadMembers.ContainsKey(type))
                Scan(type);

            foreach (MemberInfo m in deadMembers[type])
            {
                try
                {
                    object v = m is FieldInfo ? ((FieldInfo)m).GetValue(c) : (m is PropertyInfo ? ((PropertyInfo)m).GetValue(c, null) : ((MethodInfo)m).Invoke(c, null));
                    if (v is bool && (bool)v) return true;
                }
                catch { }
            }

            foreach (MemberInfo m in hpMembers[type])
            {
                try
                {
                    object v = m is FieldInfo ? ((FieldInfo)m).GetValue(c) : ((PropertyInfo)m).GetValue(c, null);
                    float f = v is int ? (int)v : (float)v;
                    if (f <= 0f) return true;
                }
                catch { }
            }
        }

        return false;
    }

    // ---------- pictures (made in code) ----------
    private static Sprite glow, ring, dot;

    private static void MakeSprites()
    {
        if (glow != null) return;

        Texture2D g = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                g.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        g.Apply(); g.filterMode = FilterMode.Bilinear; g.hideFlags = HideFlags.HideAndDontSave;
        glow = Sprite.Create(g, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
        glow.hideFlags = HideFlags.HideAndDontSave;

        Texture2D r = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 64f;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.12f);
                r.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        r.Apply(); r.filterMode = FilterMode.Bilinear; r.hideFlags = HideFlags.HideAndDontSave;
        ring = Sprite.Create(r, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 64f);
        ring.hideFlags = HideFlags.HideAndDontSave;

        Texture2D d2 = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        d2.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });
        d2.Apply(); d2.filterMode = FilterMode.Point; d2.hideFlags = HideFlags.HideAndDontSave;
        dot = Sprite.Create(d2, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 20f);
        dot.hideFlags = HideFlags.HideAndDontSave;
    }

    private SpriteRenderer MakeFx(string name, Sprite sprite, Color color, int orderOffset)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingLayerID = sr.sortingLayerID;
        r.sortingOrder = sr.sortingOrder + orderOffset;
        return r;
    }

    // ---------- orbs / embers / rings ----------
    private class Orb { public Transform t; public SpriteRenderer r; public float speed; public float age; }
    private class Ember { public Transform t; public SpriteRenderer r; public Vector3 v; public float life, max; }
    private class Ring { public Transform t; public SpriteRenderer r; public float age, max, from, to; }

    private readonly List<Orb> orbs = new List<Orb>();
    private readonly List<Ember> embers = new List<Ember>();
    private readonly List<Ring> rings = new List<Ring>();
    private SpriteRenderer aura;
    private float emberTimer;
    private float flash;
    private float collectPulse;
    private float readyTime;

    private void SpawnOrb(Vector3 pos)
    {
        Orb o = new Orb();
        SpriteRenderer r = MakeFx("BerserkerOrb", glow, new Color(1f, 0.15f, 0.1f, 1f), 6);
        r.transform.position = pos;
        r.transform.localScale = Vector3.one * 0.7f;
        o.t = r.transform;
        o.r = r;
        o.speed = 4f;
        orbs.Add(o);
    }

    private void SpawnRing(Vector3 pos, float from, float to, float time, Color color)
    {
        Ring g = new Ring();
        SpriteRenderer r = MakeFx("BerserkerRing", ring, color, 7);
        r.transform.position = pos;
        g.t = r.transform; g.r = r; g.max = time; g.from = from; g.to = to;
        rings.Add(g);
    }

    private void UpdateFx(float dt)
    {
        Vector3 target = transform.position;

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Orb o = orbs[i];
            o.age += dt;
            o.speed += 26f * dt;

            Vector3 to = target - o.t.position;

            if (to.magnitude < o.speed * dt + 0.25f || o.age > 3f)
            {
                Destroy(o.t.gameObject);
                orbs.RemoveAt(i);
                AddEnergy();
                continue;
            }

            o.t.position += to.normalized * o.speed * dt;
            float pulse = 0.55f + 0.15f * Mathf.Sin(Time.time * 30f);
            o.t.localScale = Vector3.one * pulse;
        }

        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Ember e = embers[i];
            e.life -= dt;

            if (e.life <= 0f)
            {
                Destroy(e.t.gameObject);
                embers.RemoveAt(i);
                continue;
            }

            e.t.position += e.v * dt;
            Color c = e.r.color;
            c.a = Mathf.Clamp01(e.life / e.max);
            e.r.color = c;
        }

        for (int i = rings.Count - 1; i >= 0; i--)
        {
            Ring g = rings[i];
            g.age += dt;

            if (g.age >= g.max)
            {
                Destroy(g.t.gameObject);
                rings.RemoveAt(i);
                continue;
            }

            float k = g.age / g.max;
            g.t.localScale = Vector3.one * Mathf.Lerp(g.from, g.to, 1f - (1f - k) * (1f - k));
            Color c = g.r.color;
            c.a = 1f - k;
            g.r.color = c;
        }

        if (active)
        {
            if (aura != null)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
                aura.transform.position = transform.position + new Vector3(0f, -0.15f, 0f);
                aura.transform.localScale = Vector3.one * (3.4f + 0.4f * p);
                Color c = new Color(1f, 0.1f, 0.05f, 0.28f + 0.14f * p);
                aura.color = c;
            }

            emberTimer -= dt;

            while (emberTimer <= 0f)
            {
                emberTimer += 0.045f;
                Ember e = new Ember();
                SpriteRenderer r = MakeFx("BerserkerEmber", dot, new Color(1f, Random.Range(0.1f, 0.5f), 0.05f, 1f), 4);
                Vector3 p0 = transform.position + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-1.2f, 0.2f), 0f);
                r.transform.position = p0;
                r.transform.localScale = Vector3.one * Random.Range(0.08f, 0.2f);
                e.t = r.transform; e.r = r;
                e.v = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.2f, 2.6f), 0f);
                e.max = e.life = Random.Range(0.45f, 0.9f);
                embers.Add(e);
            }
        }

        if (flash > 0f) flash -= dt;
        if (collectPulse > 0f) collectPulse -= dt;
    }

    private void AddEnergy()
    {
        if (active || energy >= killsRequired)
            return;

        energy++;
        collectPulse = 0.35f;

        SpawnRing(transform.position, 0.4f, 2.2f, 0.3f, new Color(1f, 0.25f, 0.15f, 1f));

        if (energy >= killsRequired)
            readyTime = 0f;
    }

    // ---------- setup ----------
    private void Awake()
    {
        Instance = this;
        controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
        guard = GetComponent<PlayerGuard>();
        special = GetComponent<PlayerSpecialAttack>();
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        MakeSprites();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnDisable()
    {
        if (active && (health == null || !health.IsDead()))
            End();
    }

    // ---------- update ----------
    private void Update()
    {
        float dt = Time.deltaTime;

        if (health != null && health.IsDead())
        {
            if (active)
            {
                active = false;
                if (aura != null) Destroy(aura.gameObject);
            }
            return;
        }

        if (guard == null) guard = GetComponent<PlayerGuard>();

        // enemies that were hit: did one die?
        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            Tracked t = tracked[i];

            if (t.go != null)
                t.lastPos = t.go.transform.position;

            if (IsDeadNow(t))
            {
                tracked.RemoveAt(i);

                if (t.go != null)
                    counted.Add(t.go.GetInstanceID());

                if (!active && energy < killsRequired)
                    SpawnOrb(t.lastPos + Vector3.up * 0.4f);

                continue;
            }

            if (Time.time - t.lastHit > 15f)
                tracked.RemoveAt(i);
        }

        UpdateFx(dt);

        BossCheck(dt);

        if (active)
        {
            if (!infinite)
            {
                timer -= dt;

                if (timer <= 0f)
                    End();
            }
        }
        else if (Ready)
        {
            readyTime += dt;

            if (Keyboard.current != null && Keyboard.current[activateKey].wasPressedThisFrame)
                TryActivate();
        }
    }

    // ---------- boss fight: infinite berserker ----------
    // In the levels with a boss (Level 4 Frost Fang, Level 8 Ignivar, Level 12 Cyber Overlord), once every other enemy is
    // down the warrior stays berserker for the whole boss fight.
    private bool infinite;
    private bool bossScanned;
    private float bossCheckTimer;
    private readonly List<Tracked> bosses = new List<Tracked>();
    private readonly List<Tracked> others = new List<Tracked>();

    public bool Infinite { get { return infinite; } }

    private static bool IsBossType(string n)
    {
        return n == "FrostFangAI" || n == "IgnivarAI" || n == "CyberOverlordAI";
    }

    private void ScanBosses()
    {
        bossScanned = true;

        foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue;

            string n = m.GetType().Name;
            bool boss = IsBossType(n);

            if (!boss && !(n.EndsWith("AI") || n.EndsWith("Health")))
                continue;

            if (n == "PlayerHealth" || m.gameObject == gameObject)
                continue;

            Tracked t = new Tracked();
            t.go = m.gameObject;
            t.comps = m.gameObject.GetComponentsInParent<MonoBehaviour>(true);
            t.lastPos = m.transform.position;

            (boss ? bosses : others).Add(t);
        }
    }

    private void BossCheck(float dt)
    {
        if (!bossScanned)
        {
            ScanBosses();
            return;
        }

        if (bosses.Count == 0)
            return;

        bossCheckTimer -= dt;

        if (bossCheckTimer > 0f)
            return;

        bossCheckTimer = 0.3f;

        bool bossAlive = false;
        foreach (Tracked b in bosses)
            if (!IsDeadNow(b)) { bossAlive = true; break; }

        bool othersAlive = false;
        foreach (Tracked o in others)
            if (!IsDeadNow(o)) { othersAlive = true; break; }

        if (bossAlive && !othersAlive)
        {
            if (!infinite)
            {
                infinite = true;

                if (!active)
                    Activate(true);
            }
        }
        else if (infinite && !bossAlive)
        {
            infinite = false;

            if (active)
                End();
        }
    }

    public bool TryActivate()
    {
        if (active || energy < killsRequired || Time.timeScale <= 0f)
            return false;

        if (health != null && health.IsDead())
            return false;

        if (guard != null && guard.IsActive)
            return false;

        if (special != null && special.IsCasting)
            return false;

        Activate(false);
        return true;
    }

    private void Activate(bool free)
    {
        active = true;
        timer = duration;

        if (!free)
            energy = 0;
        flash = 0.35f;

        // the red berserker pictures
        RuntimeAnimatorController over = Resources.Load<RuntimeAnimatorController>("BerserkerOverride");

        if (animator != null && over != null)
        {
            normalController = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = over;
        }

        if (controller != null)
        {
            baseMoveSpeed = controller.moveSpeed;
            baseHit1 = controller.attack1HitPoint;
            baseHit2 = controller.attack2HitPoint;
            baseHit3 = controller.attack3HitPoint;

            controller.moveSpeed = baseMoveSpeed * moveSpeedMultiplier;
            controller.attack1HitPoint = baseHit1;
            controller.attack2HitPoint = baseHit2;
            controller.attack3HitPoint = baseHit3;
        }

        aura = MakeFx("BerserkerAura", glow, new Color(1f, 0.1f, 0.05f, 0.35f), -1);

        SpawnRing(transform.position, 0.5f, 7f, 0.55f, new Color(1f, 0.2f, 0.1f, 1f));
        SpawnRing(transform.position, 0.3f, 4.5f, 0.4f, new Color(1f, 0.7f, 0.3f, 1f));

        if (health != null && awakenImmunity > 0f)
            StartCoroutine(Immunity());
    }

    private System.Collections.IEnumerator Immunity()
    {
        health.SetInvincible(true);
        yield return new WaitForSeconds(awakenImmunity);

        if (health != null)
            health.SetInvincible(false);
    }

    private void End()
    {
        active = false;
        infinite = false;

        if (animator != null && normalController != null)
            animator.runtimeAnimatorController = normalController;

        if (controller != null)
        {
            controller.moveSpeed = baseMoveSpeed;
            controller.attack1HitPoint = baseHit1;
            controller.attack2HitPoint = baseHit2;
            controller.attack3HitPoint = baseHit3;
        }

        if (aura != null)
            Destroy(aura.gameObject);

        SpawnRing(transform.position, 0.5f, 3.5f, 0.35f, new Color(0.8f, 0.8f, 0.8f, 1f));
    }

    // ---------- on-screen display ----------
    private GUIStyle label;

    private void OnGUI()
    {
        if (Time.timeScale <= 0f || (health != null && health.IsDead()))
            return;

        if (flash > 0f)
        {
            GUI.color = new Color(1f, 0.1f, 0.05f, flash / 0.35f * 0.4f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }

        if (PlayerSkillHud.Enabled)
        {
            GUI.color = Color.white;
            return;
        }

        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
        }

        label.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);

        float x = Screen.width * 0.02f;
        float y = Screen.height * 0.76f;
        float segW = Screen.height * 0.05f;
        float segH = Screen.height * 0.018f;
        float gap = Screen.height * 0.006f;

        string text;
        Color textColor;

        if (active)
        {
            text = infinite ? "BERSERKER  -  INFINITE" : "BERSERKER  -  " + Mathf.CeilToInt(timer) + "s";
            textColor = new Color(1f, 0.35f, 0.2f);
        }
        else if (energy >= killsRequired)
        {
            text = "[R]  BERSERKER READY!";
            float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            textColor = Color.Lerp(new Color(1f, 0.35f, 0.2f), new Color(1f, 0.85f, 0.4f), p);
        }
        else
        {
            text = "Berserker energy  "+ energy + "/" + killsRequired;
            textColor = new Color(1f, 0.6f, 0.5f);
        }

        GUI.color = Color.white;
        label.normal.textColor = Color.black;
        GUI.Label(new Rect(x + 2f, y + 2f, Screen.width * 0.35f, Screen.height * 0.045f), text, label);
        label.normal.textColor = textColor;
        GUI.Label(new Rect(x, y, Screen.width * 0.35f, Screen.height * 0.045f), text, label);

        float by = y + Screen.height * 0.048f;

        if (active)
        {
            float w = segW * killsRequired + gap * (killsRequired - 1);
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(x, by, w, segH), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.25f, 0.1f);
            GUI.DrawTexture(new Rect(x, by, w * (infinite ? 1f : Mathf.Clamp01(timer / duration)), segH), Texture2D.whiteTexture);
        }
        else
        {
            for (int i = 0; i < killsRequired; i++)
            {
                Rect r = new Rect(x + i * (segW + gap), by, segW, segH);
                GUI.color = new Color(0f, 0f, 0f, 0.65f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);

                if (i < energy)
                {
                    bool full = energy >= killsRequired;
                    float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                    GUI.color = full ? Color.Lerp(new Color(1f, 0.2f, 0.1f), new Color(1f, 0.85f, 0.4f), p) : new Color(1f, 0.2f, 0.1f);

                    if (i == energy - 1 && collectPulse > 0f)
                        GUI.color = Color.white;

                    GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), Texture2D.whiteTexture);
                }
            }
        }

        GUI.color = Color.white;
    }

    // ---------- every level gets the berserker ----------
    private static bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (scene, mode) => Install();
        }

        Install();
    }

    public static void Install()
    {
        foreach (PlayerHealth p in Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
        {
            if (p.GetComponent<PlayerController>() == null)
                continue;

            if (p.GetComponent<BerserkerMode>() == null)
                p.gameObject.AddComponent<BerserkerMode>();
        }
    }
}
