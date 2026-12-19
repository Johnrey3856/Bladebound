using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// Hero select screen shown between the main menu and the level select.
// Arrows (or A/D, Left/Right) browse the heroes, Confirm saves the choice (HeroSelection).
public class HeroSelectMenu : MonoBehaviour
{
    [System.Serializable]
    public class Hero
    {
        public string id;
        public string title;
        [TextArea] public string description;
        public string stats;
        public Sprite[] frames;      // idle animation (or a single still)
        public Sprite pedestal;
        public float targetHeight = 440f;
        public float yOffset = 0f;   // fine tune of the standing height on the pedestal
        public float fps = 9f;
        public bool locked;
    }

    public Hero[] heroes;
    public Image character;
    public Image pedestal;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descText;
    public TextMeshProUGUI statsText;
    public Image[] slotFrames;
    public Button confirmButton;
    public TextMeshProUGUI confirmLabel;
    public GameObject mainMenuCanvas;
    public LevelSelectMenu levelSelect;
    public float standY = -40f;

    private int index;
    public int Index { get { return index; } }
    private Color[] baseColors;
    private float clock;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    private static readonly Color Dim = new Color(0.55f, 0.55f, 0.6f, 1f);

    private void OnEnable()
    {
        if (baseColors == null && slotFrames != null)
        {
            baseColors = new Color[slotFrames.Length];
            for (int i = 0; i < slotFrames.Length; i++) baseColors[i] = slotFrames[i] != null ? slotFrames[i].color : Color.white;
        }
        index = 0;
        string saved = HeroSelection.Current;
        for (int i = 0; i < heroes.Length; i++) if (heroes[i].id == saved) index = i;
        clock = 0f;
        Show();
    }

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

    public void Next() { Pick((index + 1) % heroes.Length); }
    public void Prev() { Pick((index - 1 + heroes.Length) % heroes.Length); }

    public void Pick(int i)
    {
        index = Mathf.Clamp(i, 0, heroes.Length - 1);
        clock = 0f;
        Show();
    }

    public void Confirm()
    {
        Hero h = heroes[index];
        if (h.locked) return;
        HeroSelection.Current = h.id;
        gameObject.SetActive(false);
        if (levelSelect != null) levelSelect.Open();
    }

    private void Show()
    {
        Hero h = heroes[index];
        if (nameText != null) nameText.text = h.locked ? "???" : h.title;
        if (descText != null) descText.text = h.locked ? "Coming soon." : h.description;
        if (statsText != null) statsText.text = h.locked ? "" : h.stats;
        if (pedestal != null) { pedestal.sprite = h.pedestal; pedestal.SetNativeSize(); pedestal.rectTransform.sizeDelta *= 1.7f; }

        for (int i = 0; slotFrames != null && i < slotFrames.Length; i++)
        {
            if (slotFrames[i] == null) continue;
            bool sel = i == index;
            slotFrames[i].rectTransform.localScale = Vector3.one * (sel ? 1.15f : 1f);
            slotFrames[i].color = baseColors[i] * (sel ? Color.white : new Color(0.7f, 0.7f, 0.75f, 1f));
            Outline o = slotFrames[i].GetComponent<Outline>();
            if (o != null) o.effectColor = sel ? Gold : new Color(0, 0, 0, 0);
        }

        if (confirmButton != null) confirmButton.interactable = !h.locked;
        if (confirmLabel != null)
            confirmLabel.text = h.locked ? "LOCKED" : (h.id == HeroSelection.Current ? "CONTINUE" : "SELECT");
        Animate();
    }

    private void Animate()
    {
        Hero h = heroes[index];
        if (h.frames == null || h.frames.Length == 0) { character.enabled = false; return; }
        character.enabled = true;

        int f = h.frames.Length > 1 ? (int)(clock * h.fps) % h.frames.Length : 0;
        Sprite s = h.frames[f];
        float maxH = 1f;
        foreach (Sprite sp in h.frames) maxH = Mathf.Max(maxH, sp.rect.height);
        float k = h.targetHeight / maxH;

        character.sprite = s;
        RectTransform rt = character.rectTransform;
        rt.sizeDelta = new Vector2(s.rect.width, s.rect.height) * k;
        // keep the sprite pivot (body centre) fixed so frames of different size do not jitter
        rt.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
        rt.anchoredPosition = new Vector2(0f, standY + h.yOffset);
        character.color = h.locked ? new Color(0.75f, 0.75f, 0.75f, 1f) : Color.white;
    }

    private void Update()
    {
        clock += Time.unscaledDeltaTime;
        Animate();

        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame) Close();
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Prev();
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Next();
        if (kb.enterKey.wasPressedThisFrame) Confirm();
    }
}
