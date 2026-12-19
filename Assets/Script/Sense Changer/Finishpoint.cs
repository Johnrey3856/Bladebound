using UnityEngine;

// =============================================================
// FINISH POINT (level exit)
//
// The exit stays LOCKED until every enemy in the level is dead.
// - Touch it while enemies are alive: a message tells you how
//   many are left and you are NOT let through.
// - Kill the last enemy: the exit unlocks. If you are already
//   standing on it you go through straight away.
// - Levels without enemies are never locked.
//
// Untick "Require All Enemies Dead" on a specific exit to turn
// the lock off for that exit.
// =============================================================

public class FinishPoint : MonoBehaviour
{
    [SerializeField] bool goNextLevel;
    [SerializeField] string levelName;

    [Header("Level Lock")]
    [Tooltip("The exit stays locked until every enemy in the level is dead.")]
    [SerializeField] bool requireAllEnemiesDead = true;

    // read by the on-screen HUD (PlayerSkillHud)
    public static bool CounterActive;
    public static int EnemiesLeft;
    public static int EnemiesTotal;
    public static float UnlockedUntil;

    private int enemiesLeft;
    private float countTimer;
    private float blockedMessageUntil;
    private float unlockedMessageUntil;
    private bool leaving;

    private GUIStyle textStyle;

    private void Start()
    {
        enemiesLeft = EnemyTracker.CountAlive();
        CounterActive = requireAllEnemiesDead;
        EnemiesLeft = enemiesLeft;
        EnemiesTotal = enemiesLeft;
        UnlockedUntil = 0f;
    }

    private void OnDestroy()
    {
        CounterActive = false;
    }

    // Keep the enemy count fresh (a few times per second is plenty)
    private void Update()
    {
        if (!requireAllEnemiesDead)
            return;

        countTimer -= Time.unscaledDeltaTime;

        if (countTimer > 0f)
            return;

        countTimer = 0.25f;

        int now = EnemyTracker.CountAlive();

        // The last enemy just died -> tell the player the exit is open
        if (enemiesLeft > 0 && now == 0)
        {
            unlockedMessageUntil = Time.unscaledTime + 4f;
            UnlockedUntil = unlockedMessageUntil;
        }

        enemiesLeft = now;
        EnemiesLeft = now;

        if (now > EnemiesTotal)
            EnemiesTotal = now;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryPass(collision);
    }

    // Lets a player who is waiting on the exit go through the moment
    // the last enemy dies.
    private void OnTriggerStay2D(Collider2D collision)
    {
        TryPass(collision);
    }

    private void TryPass(Collider2D collision)
    {
        if (leaving || !collision.CompareTag("Player"))
            return;

        if (requireAllEnemiesDead)
        {
            int left = EnemyTracker.CountAlive();

            if (left > 0)
            {
                enemiesLeft = left;
                blockedMessageUntil = Time.unscaledTime + 2.5f;
                return;
            }
        }

        leaving = true;

        // finishing a level unlocks the next one in the level select
        LevelProgress.CompleteCurrentLevel();

        if (goNextLevel)
        {
            SceneController.instance.NextLevel();
        }
        else
        {
            SceneController.instance.LoadScene(levelName);
        }
    }

    // =========================================================
    // ON-SCREEN TEXT
    // =========================================================

    private void OnGUI()
    {
        // the pause menu and the death screen stop time; this on-screen text is drawn ABOVE every
        // menu, so it must hide itself while the game is stopped
        if (Time.timeScale <= 0f)
            return;

        if (!requireAllEnemiesDead)
            return;

        string text = null;
        bool big = false;

        if (Time.unscaledTime < blockedMessageUntil && enemiesLeft > 0)
        {
            text = "Defeat all enemies to open the exit!  (" + enemiesLeft + " left)";
            big = true;
        }
        else if (Time.unscaledTime < unlockedMessageUntil)
        {
            text = "Exit unlocked!";
            big = true;
        }
        else if (enemiesLeft > 0 && !PlayerSkillHud.Enabled)
        {
            text = "Enemies left: " + enemiesLeft;
        }

        if (text == null)
            return;

        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.alignment = TextAnchor.MiddleCenter;
            textStyle.fontStyle = FontStyle.Bold;
        }

        textStyle.fontSize = Mathf.RoundToInt(Screen.height * (big ? 0.045f : 0.03f));

        float width = Screen.width;
        float height = Screen.height * 0.08f;
        float y = big ? Screen.height * 0.12f : Screen.height * 0.03f;

        Rect rect = new Rect(0f, y, width, height);

        // dark shadow, then the text on top so it is readable on any background
        textStyle.normal.textColor = Color.black;
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, textStyle);

        textStyle.normal.textColor = big ? new Color(1f, 0.85f, 0.2f) : Color.white;
        GUI.Label(rect, text, textStyle);
    }
}