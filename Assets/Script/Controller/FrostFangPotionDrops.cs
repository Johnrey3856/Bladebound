using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =============================================================
// FROST FANG POTION DROPS
//
// While you fight the boss, it throws you a lifeline.
//
// Every time the player HURTS the boss, it may drop a health
// potion at a random spot nearby, but only when the player is
// really in trouble:
//   - the player's health is low (default: 40% or less), OR
//   - the player just took a critical hit (one hit of 20+ damage)
//
// To keep it fair:
//   - a short cooldown between drops
//   - never more than a few potions on the ground at once
//   - potions disappear after a while (they blink before they go)
//
// The potion lands on real ground at a random distance to the left
// or right of the player, never right on top of the boss.
//
// Everything is adjustable in the Inspector.
// =============================================================

public class FrostFangPotionDrops : MonoBehaviour
{
    [Header("Potion")]
    [Tooltip("The potion that gets dropped (the same one used in the levels).")]
    public GameObject potionPrefab;

    [Header("When the boss drops a potion")]
    [Tooltip("Drop when the player's health is at or below this share of max health (0.4 = 40%).")]
    [Range(0.05f, 1f)] public float lowHealthPercent = 0.4f;

    [Tooltip("...or when the player just took one single hit at least this big (a critical hit).")]
    public int criticalHitDamage = 20;

    [Tooltip("How many seconds a critical hit keeps counting.")]
    public float criticalWindow = 8f;

    [Tooltip("Chance to drop each time the player hurts the boss while the conditions above are true.")]
    [Range(0f, 1f)] public float dropChance = 0.7f;

    [Tooltip("Minimum seconds between two drops.")]
    public float cooldown = 5f;

    [Tooltip("Never more than this many dropped potions on the ground at once.")]
    public int maxPotionsOnField = 2;

    [Header("Where it lands")]
    [Tooltip("The potion lands up to this far left or right of the player.")]
    public float horizontalRange = 12f;

    [Tooltip("Never closer than this to the boss.")]
    public float minDistanceFromBoss = 3f;

    [Tooltip("How high above the ground the potion starts falling from.")]
    public float dropHeight = 7f;

    [Tooltip("Seconds before an uncollected potion disappears.")]
    public float potionLifetime = 25f;

    [Header("Message")]
    public bool showMessage = true;

    [Tooltip("Shown when the potion drops because the player's health is low.")]
    public string lowHealthMessage = "LOW HP!  Grab the potion!";

    [Tooltip("Shown when the potion drops because the player took a critical hit.")]
    public string criticalHitMessage = "CRITICAL DAMAGE!  Grab the potion!";

    private FrostFangAI boss;
    private PlayerHealth playerHealth;

    private float lastBossHealth = -1f;
    private int lastPlayerHealth = -1;
    private float lastCriticalTime = -999f;
    private float nextDropTime;
    private float messageUntil;

    private readonly List<GameObject> potions = new List<GameObject>();
    private GUIStyle textStyle;
    private string messageText = "";

    private void Awake()
    {
        boss = GetComponent<FrostFangAI>();

        if (boss == null)
            boss = GetComponentInParent<FrostFangAI>();
    }

    private void Start()
    {
        FindPlayer();
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject == null)
            return;

        playerHealth = playerObject.GetComponent<PlayerHealth>();

        if (playerHealth == null)
            return;

        lastPlayerHealth = playerHealth.CurrentHealth;
        playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
    }

    // Remember when the player took a critical (big) hit
    private void HandlePlayerHealthChanged(int current, int max)
    {
        if (lastPlayerHealth >= 0 && lastPlayerHealth - current >= criticalHitDamage)
            lastCriticalTime = Time.time;

        lastPlayerHealth = current;
    }

    private void Update()
    {
        if (playerHealth == null)
            FindPlayer();

        if (boss == null)
            return;

        float health = boss.GetCurrentHealth();

        // dead (or not set up yet)
        if (health <= 0f)
        {
            lastBossHealth = health;
            return;
        }

        // the boss lost health -> the player hit it
        if (lastBossHealth > 0f && health < lastBossHealth - 0.01f)
            OnBossHurt();

        lastBossHealth = health;
    }

    private void OnBossHurt()
    {
        if (potionPrefab == null)
            return;

        if (playerHealth == null || playerHealth.IsDead())
            return;

        if (Time.time < nextDropTime)
            return;

        potions.RemoveAll(p => p == null);

        if (potions.Count >= maxPotionsOnField)
            return;

        bool lowHealth = playerHealth.GetHealthPercentage() <= lowHealthPercent;
        bool criticalHit = Time.time - lastCriticalTime <= criticalWindow;

        if (!lowHealth && !criticalHit)
            return;

        if (Random.value > dropChance)
            return;

        // the message depends on WHY the player is getting a potion
        messageText = lowHealth ? lowHealthMessage : criticalHitMessage;

        if (DropPotion())
        {
            nextDropTime = Time.time + cooldown;

            // one critical hit earns one potion
            lastCriticalTime = -999f;
        }
    }

    // Public so it can also be triggered by hand (testing / other scripts)
    public bool DropPotion()
    {
        if (potionPrefab == null || playerHealth == null)
            return false;

        Transform player = playerHealth.transform;

        for (int attempt = 0; attempt < 15; attempt++)
        {
            float x = player.position.x + Random.Range(-horizontalRange, horizontalRange);

            if (Mathf.Abs(x - transform.position.x) < minDistanceFromBoss)
                continue;

            // find the ground under that spot
            Vector2 origin = new Vector2(x, player.position.y + dropHeight);

            RaycastHit2D[] hits =
                Physics2D.RaycastAll(origin, Vector2.down, dropHeight + 30f);

            float groundY = float.NaN;

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger)
                    continue;

                if (!hit.collider.CompareTag("Ground"))
                    continue;

                // ignore a hit from a ray that started inside a wall
                if (hit.distance <= 0.001f)
                    continue;

                groundY = hit.point.y;
                break;
            }

            if (float.IsNaN(groundY))
                continue;

            // it has to be somewhere the player can actually reach
            if (groundY > player.position.y + 2.5f || groundY < player.position.y - 8f)
                continue;

            // the resting spot must not be inside a wall
            Collider2D blocker = Physics2D.OverlapCircle(new Vector2(x, groundY + 0.6f), 0.25f);

            if (blocker != null && !blocker.isTrigger && blocker.CompareTag("Ground"))
                continue;

            SpawnPotion(x, groundY);
            return true;
        }

        return false;
    }

    private void SpawnPotion(float x, float groundY)
    {
        GameObject potion = Instantiate(
            potionPrefab,
            new Vector3(x, groundY + dropHeight, 0f),
            Quaternion.identity
        );

        potion.name = "Boss Potion";

        // rest with the bottom of the sprite just above the ground
        SpriteRenderer sprite = potion.GetComponentInChildren<SpriteRenderer>();

        float half = sprite != null ? sprite.bounds.extents.y : 0.5f;
        float centreOffset = sprite != null ? sprite.bounds.center.y - potion.transform.position.y : 0f;
        float restY = groundY + 0.1f + half - centreOffset;

        potions.Add(potion);

        messageUntil = Time.time + 3f;

        StartCoroutine(PotionRoutine(potion, restY));
    }

    private IEnumerator PotionRoutine(GameObject potion, float restY)
    {
        // fall from above
        while (potion != null && potion.transform.position.y > restY + 0.001f)
        {
            Vector3 p = potion.transform.position;
            p.y = Mathf.MoveTowards(p.y, restY, 14f * Time.deltaTime);
            potion.transform.position = p;

            yield return null;
        }

        // float gently until collected or expired
        SpriteRenderer sprite = potion != null ? potion.GetComponentInChildren<SpriteRenderer>() : null;
        float age = 0f;

        while (potion != null && age < potionLifetime)
        {
            age += Time.deltaTime;

            Vector3 p = potion.transform.position;
            p.y = restY + Mathf.Sin(age * 3f) * 0.08f;
            potion.transform.position = p;

            // blink during the last 3 seconds so the player knows it is about to vanish
            if (sprite != null && potionLifetime - age < 3f)
                sprite.enabled = Mathf.FloorToInt(age * 8f) % 2 == 0;

            yield return null;
        }

        if (potion != null)
            Destroy(potion);
    }

    private void OnGUI()
    {
        // the pause menu and the death screen stop time; this on-screen text is drawn ABOVE every
        // menu, so it must hide itself while the game is stopped
        if (Time.timeScale <= 0f)
            return;

        if (!showMessage || Time.time >= messageUntil)
            return;

        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.alignment = TextAnchor.MiddleCenter;
            textStyle.fontStyle = FontStyle.Bold;
        }

        textStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.04f);

        Rect rect = new Rect(0f, Screen.height * 0.12f, Screen.width, Screen.height * 0.08f);
        string text = string.IsNullOrEmpty(messageText) ? lowHealthMessage : messageText;

        textStyle.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, textStyle);

        textStyle.normal.textColor = new Color(1f, 0.35f, 0.3f);   // warning red
        GUI.Label(rect, text, textStyle);
    }
}
