using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// =============================================================
// START MENU: LEVEL SELECT
//
//   Tools > Start Menu > Add Level Select
//
// Adds a separate "LevelSelectCanvas" to the Starting menu scene (it scales
// with the screen, so it fits any resolution) and makes the Start button
// open it. Nothing else in the scene is changed. A backup of the scene
// is made first (Backups/start_menu/).
// =============================================================
public static class StartMenuLevelSelectBuilder
{
    private const string ScenePath = "Assets/Scenes/Starting menu.unity";
    private const string SheetPath = "Assets/Bladebound/Backgrounds/Each level v2.png";

    private static readonly Color Cream = new Color(0.93f, 0.87f, 0.78f, 1f);
    private static readonly Color Red = new Color(0.86f, 0.15f, 0.15f, 1f);
    private static readonly Color Plate = new Color(12f / 255f, 13f / 255f, 32f / 255f, 1f);

    [MenuItem("Tools/Start Menu/Add Level Select")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();

        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Level Select", "Open the Starting menu scene first.", "OK");
            return;
        }

        if (scene.isDirty)
        {
            EditorUtility.DisplayDialog("Level Select", "The Starting menu has unsaved changes. Save or revert them first.", "OK");
            return;
        }

        if (GameObject.Find("LevelSelectCanvas") != null)
        {
            Debug.LogWarning("StartMenuLevelSelectBuilder: LevelSelectCanvas already exists. Nothing done.");
            return;
        }

        GameObject mainCanvas = GameObject.Find("Button");
        Button start = mainCanvas != null ? mainCanvas.transform.Find("StartButton").GetComponent<Button>() : null;

        if (start == null)
        {
            Debug.LogError("StartMenuLevelSelectBuilder: StartButton not found.");
            return;
        }

        // sprites
        var sprites = new System.Collections.Generic.Dictionary<string, Sprite>();

        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(SheetPath))
        {
            Sprite s = o as Sprite;

            if (s != null)
                sprites[s.name] = s;
        }

        for (int i = 1; i <= 12; i++)
        {
            if (!sprites.ContainsKey("Level_" + i.ToString("00")))
            {
                Debug.LogError("StartMenuLevelSelectBuilder: sprite Level_" + i.ToString("00") + " is missing in 'Each level v2'.");
                return;
            }
        }

        // backup
        string root = Directory.GetParent(Application.dataPath).FullName;
        string dir = Path.Combine(root, "Backups/start_menu");
        Directory.CreateDirectory(dir);
        string backup = Path.Combine(dir, "Starting menu.unity.before");

        if (File.Exists(backup))
            backup = Path.Combine(dir, "Starting menu.unity.before_" + System.DateTime.Now.ToString("HHmmss"));

        File.Copy(Path.Combine(root, ScenePath), backup);

        // ---------------------------------------------------------
        // canvas
        // ---------------------------------------------------------
        GameObject canvasGo = new GameObject("LevelSelectCanvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();
        LevelSelectMenu menu = canvasGo.AddComponent<LevelSelectMenu>();
        menu.mainMenuCanvas = mainCanvas;

        // dim (also blocks clicks on the main menu behind it)
        GameObject dim = Child(canvasGo.transform, "Dim");
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0.02f, 0.02f, 0.06f, 0.95f);

        // title
        GameObject title = Child(canvasGo.transform, "Title");
        RectTransform tr = title.GetComponent<RectTransform>();
        tr.anchoredPosition = new Vector2(0f, 470f);
        tr.sizeDelta = new Vector2(900f, 90f);
        TextMeshProUGUI tt = title.AddComponent<TextMeshProUGUI>();
        Style(tt, "SELECT LEVEL", 72f, Cream);
        tt.raycastTarget = false;

        // cards: 4 columns x 3 rows
        const float cardW = 290f;
        const float cardH = 210f;
        float[] cols = { -570f, -190f, 190f, 570f };
        float[] rows = { 195f, -50f, -295f };

        for (int n = 1; n <= 12; n++)
        {
            int index = n - 1;
            float x = cols[index % 4];
            float y = rows[index / 4];

            GameObject card = Child(canvasGo.transform, "Level " + n.ToString("00"));
            RectTransform cr = card.GetComponent<RectTransform>();
            cr.anchoredPosition = new Vector2(x, y);
            cr.sizeDelta = new Vector2(cardW, cardH);

            Image img = card.AddComponent<Image>();
            img.sprite = sprites["Level_" + n.ToString("00")];
            img.preserveAspect = true;

            Button b = card.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.selectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            b.colors = cb;
            UnityEventTools.AddIntPersistentListener(b.onClick, menu.LoadLevel, n);

            // the picture already shows "LEVEL n"; a LOCKED tag is shown on top while the level is closed
            GameObject lockGo = Child(card.transform, "Lock");
            Stretch(lockGo.GetComponent<RectTransform>());
            Image lockDim = lockGo.AddComponent<Image>();
            lockDim.color = new Color(0f, 0f, 0f, 0.35f);
            lockDim.raycastTarget = false;

            GameObject lockLabel = Child(lockGo.transform, "Label");
            RectTransform lr = lockLabel.GetComponent<RectTransform>();
            lr.anchoredPosition = new Vector2(0f, 8f);
            lr.sizeDelta = new Vector2(cardW * 0.8f, 60f);
            TextMeshProUGUI lt = lockLabel.AddComponent<TextMeshProUGUI>();
            Style(lt, "LOCKED", 36f, new Color(0.9f, 0.9f, 0.92f, 1f));
            lt.raycastTarget = false;
            lockGo.SetActive(false);
        }

        // back button
        GameObject back = Child(canvasGo.transform, "BackButton");
        RectTransform br = back.GetComponent<RectTransform>();
        br.anchoredPosition = new Vector2(-770f, 470f);
        br.sizeDelta = new Vector2(220f, 89f);
        Image bi = back.AddComponent<Image>();
        bi.sprite = sprites["Back"];
        bi.preserveAspect = true;
        Button bb = back.AddComponent<Button>();
        bb.targetGraphic = bi;
        ColorBlock bc = bb.colors;
        bc.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        bc.highlightedColor = Color.white;
        bc.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        bb.colors = bc;
        UnityEventTools.AddVoidPersistentListener(bb.onClick, menu.Close);

        canvasGo.SetActive(false);

        // ---------------------------------------------------------
        // the Start button opens the level select
        // ---------------------------------------------------------
        while (start.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(start.onClick, 0);

        UnityEventTools.AddVoidPersistentListener(start.onClick, menu.Open);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        string text = File.ReadAllText(Path.Combine(root, ScenePath));

        foreach (string n in new[] { "LevelSelectCanvas", "Level 12", "BackButton" })
        {
            if (!text.Contains("m_Name: " + n))
                Debug.LogError("StartMenuLevelSelectBuilder: the saved scene file is missing '" + n + "'.");
        }

        Debug.Log("StartMenuLevelSelectBuilder: done. Backup: " + backup);
    }

    private static GameObject Child(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Style(TextMeshProUGUI t, string text, float size, Color color)
    {
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
    }
}
