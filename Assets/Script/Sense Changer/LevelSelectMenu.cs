using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

// Level select screen. Level 1 is always open; every other level opens
// when the one before it has been finished (see LevelProgress).
public class LevelSelectMenu : MonoBehaviour
{
    public string levelNamePrefix = "Level ";
    public GameObject mainMenuCanvas;   // hidden while this screen is open

    private static readonly Color Cream = new Color(0.93f, 0.87f, 0.78f);
    private static readonly Color Red = new Color(0.86f, 0.15f, 0.15f);
    private static readonly Color Grey = new Color(0.55f, 0.55f, 0.58f);

    public void Open()
    {
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(false);
        gameObject.SetActive(true);
    }

    public void Close()
    {
        if (mainMenuCanvas != null) mainMenuCanvas.SetActive(true);
        gameObject.SetActive(false);
    }

    public void LoadLevel(int number)
    {
        if (!LevelProgress.IsUnlocked(number)) return;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(levelNamePrefix + number);
    }

    private void OnEnable()
    {
        Refresh();
    }

    // Locks every card past the highest unlocked level.
    public void Refresh()
    {
        for (int i = 1; i <= LevelProgress.LevelCount; i++)
        {
            Transform card = transform.Find("Level " + i.ToString("00"));
            if (card == null) continue;

            bool open = LevelProgress.IsUnlocked(i);

            Button b = card.GetComponent<Button>();
            if (b != null)
            {
                b.interactable = open;
                ColorBlock c = b.colors;
                c.disabledColor = new Color(0.28f, 0.28f, 0.32f, 1f);
                b.colors = c;
            }

            // the "Lock" cover is shown while the level is closed
            Transform cover = card.Find("Lock");
            if (cover != null) cover.gameObject.SetActive(!open);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }
}
