using UnityEngine;
using UnityEngine.SceneManagement;

// The pictures of the Guard skill (Skills 2.png). Lives in Resources so every level gets the
// Guard automatically: PlayerGuard is added to the warrior when a level loads.
public class GuardFrames : ScriptableObject
{
    public Sprite[] idle;
    public Sprite[] raise;
    public Sprite[] hold;
    public Sprite[] block;
    public Sprite[] recover;
    public Sprite[] bRaise;
    public Sprite[] bHold;
    public Sprite[] bBlock;
    public Sprite[] bRecover;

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
        GuardFrames frames = Resources.Load<GuardFrames>("GuardFrames");

        if (frames == null)
            return;

        PlayerHealth[] players = Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);

        foreach (PlayerHealth p in players)
        {
            if (p.GetComponent<PlayerController>() == null)
                continue;

            PlayerGuard g = p.GetComponent<PlayerGuard>();

            if (g == null)
                g = p.gameObject.AddComponent<PlayerGuard>();

            g.bRaise = frames.bRaise;
            g.bHold = frames.bHold;
            g.bBlock = frames.bBlock;
            g.bRecover = frames.bRecover;

            if (g.hold == null || g.hold.Length == 0)
            {
                g.idle = frames.idle;
                g.raise = frames.raise;
                g.hold = frames.hold;
                g.block = frames.block;
                g.recover = frames.recover;
            }
        }
    }
}
