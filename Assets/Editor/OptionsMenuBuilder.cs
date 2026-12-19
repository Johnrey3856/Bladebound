using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =============================================================
// OPTIONS MENU BUILDER
//
// Builds the Options screen (Music + SFX volume) as a prefab:
//     Assets/Bladebound/UI/OptionsPanel.prefab
// and adds it, with an Options button, to
//     - the pause menu of every level
//     - the starting menu
//
// Safe to run again: it replaces what it built before.
//     Tools > Options Menu > Build Everything
//
// A scene that already has unsaved changes is updated in memory but
// NOT saved, so it never saves somebody else's half-finished work.
// =============================================================

public static class OptionsMenuBuilder
{
    private const string PrefabFolder = "Assets/Bladebound/UI";
    private const string PrefabPath = "Assets/Bladebound/UI/OptionsPanel.prefab";

    private const string PauseSheet = "Assets/Bladebound/Backgrounds/Gemini_Generated_Image_t9yemut9yemut9ye-Photoroom.png";
    private const string MenuSheet = "Assets/Bladebound/Backgrounds/Gemini_Generated_Image_m2tr2sm2tr2sm2tr-Photoroom.png";
    private const string FrameSheet = "Assets/Bladebound/Backgrounds/Adobe Express - file.png";
    private const string PreviewClipPath = "Assets/Bladebound/Audio/player/Attack1.wav/swing1.mp3";
    private const string QuitSpritePath = "Assets/Bladebound/Backgrounds/QUIT GAME.png";            // your QUIT GAME banner

    // palette taken from the pause menu art (dark steel + crimson)
    private static readonly Color Crimson = new Color(0.86f, 0.15f, 0.15f, 1f);
    private static readonly Color DarkCrimson = new Color(0.45f, 0.07f, 0.07f, 1f);
    private static readonly Color Cream = new Color(0.93f, 0.87f, 0.78f, 1f);
    private static readonly Color Steel = new Color(0.07f, 0.07f, 0.09f, 1f);

    [MenuItem("Tools/Options Menu/Build Everything")]
    public static void BuildEverythingMenu()
    {
        Debug.Log(BuildEverything());
    }

    public static string BuildEverything()
    {
        StringBuilder log = new StringBuilder();

        GameObject prefab = BuildPrefab();
        log.AppendLine("prefab: " + PrefabPath + (prefab != null ? " (ok)" : " (FAILED)"));

        if (prefab == null)
            return log.ToString();

        // the starting menu
        log.AppendLine(ProcessScene("Assets/Scenes/Starting menu.unity", true));

        // every level
        for (int level = 1; level <= 12; level++)
            log.AppendLine(ProcessScene("Assets/Scenes/Level " + level + ".unity", false));

        AssetDatabase.SaveAssets();

        return log.ToString();
    }

    // =========================================================
    // THE PREFAB
    // =========================================================

    private static Sprite LoadSprite(string sheet, int index)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(sheet))
        {
            Sprite sprite = o as Sprite;

            if (sprite != null && sprite.name.EndsWith("_" + index))
                return sprite;
        }

        return null;
    }

    private static GameObject NewChild(GameObject parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    private static RectTransform Place(GameObject go, Vector2 position, Vector2 size)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    private static void Stretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI MakeText(
        GameObject parent, string name, string text,
        Vector2 position, Vector2 size,
        TextAlignmentOptions alignment, float fontSize, Color color)
    {
        GameObject go = NewChild(parent, name);
        Place(go, position, size);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.raycastTarget = false;

        return tmp;
    }

    private static Outline AddOutline(GameObject go, Color color, Vector2 distance)
    {
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        return outline;
    }

    private static DefaultControls.Resources BuiltInResources()
    {
        DefaultControls.Resources res = new DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        res.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        res.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        return res;
    }

    private static Slider MakeSlider(GameObject parent, string name, Vector2 position, Vector2 size)
    {
        GameObject go = DefaultControls.CreateSlider(BuiltInResources());
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        Place(go, position, size);

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0.5f;

        // ----- the track (dark steel with a crimson edge) -----
        Transform background = go.transform.Find("Background");
        RectTransform bgRect = background.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.18f);
        bgRect.anchorMax = new Vector2(1f, 0.82f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image bgImage = background.GetComponent<Image>();
        bgImage.color = Steel;
        AddOutline(background.gameObject, DarkCrimson, new Vector2(2f, -2f));

        // ----- the fill (crimson) -----
        RectTransform fillArea = go.transform.Find("Fill Area").GetComponent<RectTransform>();
        fillArea.anchorMin = new Vector2(0f, 0.18f);
        fillArea.anchorMax = new Vector2(1f, 0.82f);
        fillArea.offsetMin = new Vector2(4f, 3f);
        fillArea.offsetMax = new Vector2(-4f, -3f);

        Image fill = fillArea.Find("Fill").GetComponent<Image>();
        fill.color = Crimson;

        // ----- the handle (a round steel knob) -----
        RectTransform handleArea = go.transform.Find("Handle Slide Area").GetComponent<RectTransform>();
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(size.y * 0.5f, 0f);
        handleArea.offsetMax = new Vector2(-size.y * 0.5f, 0f);

        RectTransform handle = handleArea.Find("Handle").GetComponent<RectTransform>();
        handle.sizeDelta = new Vector2(size.y, 0f);

        Image handleImage = handle.GetComponent<Image>();
        handleImage.color = Cream;
        AddOutline(handle.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));

        return slider;
    }

    private static Button MakeBackButton(GameObject parent, Vector2 position, Vector2 size)
    {
        GameObject go = DefaultControls.CreateButton(BuiltInResources());
        go.name = "BackButton";
        go.transform.SetParent(parent.transform, false);
        Place(go, position, size);

        // the default button comes with a legacy Text child - replace it with TextMeshPro
        for (int i = go.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(go.transform.GetChild(i).gameObject);

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.13f, 0.13f, 0.16f, 1f);
        AddOutline(go, DarkCrimson, new Vector2(3f, -3f));

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.62f, 0.62f, 1f);
        colors.pressedColor = new Color(0.75f, 0.45f, 0.45f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        GameObject label = NewChild(go, "Text");
        Stretch(label);

        TextMeshProUGUI tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = "BACK";
        tmp.fontSize = 44f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Crimson;
        tmp.raycastTarget = false;

        return button;
    }

    public static GameObject BuildPrefab()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets/Bladebound", "UI");

        Sprite frameSprite = LoadSprite(FrameSheet, 0);
        Sprite titleSprite = LoadSprite(PauseSheet, 4);       // the "OPTIONS" plate

        if (frameSprite == null || titleSprite == null)
        {
            Debug.LogError("OptionsMenuBuilder: a sprite is missing (frame=" + (frameSprite != null) + ", title=" + (titleSprite != null) + ")");
            return null;
        }

        // ----- root: covers the whole screen -----
        GameObject root = new GameObject("OptionsPanel", typeof(RectTransform));
        Stretch(root);

        // ----- dim everything behind -----
        GameObject dim = NewChild(root, "Dim");
        Stretch(dim);
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.69f);
        dimImage.raycastTarget = true;

        // ----- the window (same size and art as the pause menu frame) -----
        GameObject window = NewChild(root, "Window");
        Place(window, Vector2.zero, new Vector2(872.07f, 823f));

        GameObject frame = NewChild(window, "Frame");
        Place(frame, Vector2.zero, new Vector2(872.07f, 823f));
        Image frameImage = frame.AddComponent<Image>();
        frameImage.sprite = frameSprite;
        frameImage.raycastTarget = true;          // also stops clicks reaching the buttons underneath

        GameObject title = NewChild(window, "Title");
        Place(title, new Vector2(13f, 372f), new Vector2(410.83f, 124.58f));
        Image titleImage = title.AddComponent<Image>();
        titleImage.sprite = titleSprite;
        titleImage.raycastTarget = false;

        // ----- music -----
        MakeText(window, "MusicLabel", "MUSIC", new Vector2(-170f, 175f), new Vector2(300f, 56f),
                 TextAlignmentOptions.MidlineLeft, 46f, Cream);
        TextMeshProUGUI musicValue = MakeText(window, "MusicValue", "50%", new Vector2(170f, 175f), new Vector2(300f, 56f),
                 TextAlignmentOptions.MidlineRight, 46f, Crimson);
        Slider musicSlider = MakeSlider(window, "MusicSlider", new Vector2(0f, 105f), new Vector2(560f, 44f));

        // ----- sound effects -----
        MakeText(window, "SfxLabel", "SFX", new Vector2(-170f, -10f), new Vector2(300f, 56f),
                 TextAlignmentOptions.MidlineLeft, 46f, Cream);
        TextMeshProUGUI sfxValue = MakeText(window, "SfxValue", "100%", new Vector2(170f, -10f), new Vector2(300f, 56f),
                 TextAlignmentOptions.MidlineRight, 46f, Crimson);
        Slider sfxSlider = MakeSlider(window, "SfxSlider", new Vector2(0f, -80f), new Vector2(560f, 44f));

        // ----- back -----
        Button back = MakeBackButton(window, new Vector2(0f, -215f), new Vector2(300f, 84f));

        // ----- the logic -----
        OptionsMenu menu = root.AddComponent<OptionsMenu>();
        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        so.FindProperty("musicValue").objectReferenceValue = musicValue;
        so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        so.FindProperty("sfxValue").objectReferenceValue = sfxValue;
        so.FindProperty("backButton").objectReferenceValue = back;
        so.FindProperty("sfxPreviewClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(PreviewClipPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        return prefab;
    }

    // =========================================================
    // THE SCENES
    // =========================================================

    private static string ProcessScene(string path, bool isStartingMenu)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            return path + ": scene not found";

        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = false;
        bool wasDirty = false;

        if (!scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            openedHere = true;
        }
        else
        {
            wasDirty = scene.isDirty;
        }

        string result = isStartingMenu ? SetupStartingMenu(scene) : SetupPauseMenu(scene);
        string status;

        if (result.StartsWith("skipped"))
        {
            status = result;
        }
        else if (wasDirty)
        {
            status = result + " | changed IN MEMORY only (the scene had unsaved changes - please save it yourself)";
        }
        else
        {
            EditorSceneManager.MarkSceneDirty(scene);
            status = result + (EditorSceneManager.SaveScene(scene) ? " | saved" : " | SAVE FAILED");
        }

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        return System.IO.Path.GetFileNameWithoutExtension(path) + ": " + status;
    }

    private static void ClearClickEvents(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
    }

    private static string SetupPauseMenu(Scene scene)
    {
        PauseMenu pause = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            PauseMenu found = root.GetComponentInChildren<PauseMenu>(true);

            if (found != null)
            {
                pause = found;
                break;
            }
        }

        if (pause == null)
            return "skipped (no pause menu in this scene)";

        Transform pauseTransform = pause.transform;
        Transform canvas = pauseTransform.parent;

        Transform resume = pauseTransform.Find("Resume game");
        Transform restart = pauseTransform.Find("Restart the game");
        Transform quit = pauseTransform.Find("Quit");

        if (resume == null || restart == null || quit == null)
            return "skipped (the pause menu buttons were not found)";

        // remove what an earlier run built
        Transform oldPanel = canvas.Find("OptionsPanel");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

        Transform oldButton = pauseTransform.Find("Options");
        if (oldButton != null) Object.DestroyImmediate(oldButton.gameObject);

        // ----- the Options button: a copy of the Resume button with the OPTIONS art -----
        GameObject optionsButton = Object.Instantiate(resume.gameObject, pauseTransform);
        optionsButton.name = "Options";
        optionsButton.transform.SetSiblingIndex(resume.GetSiblingIndex() + 1);
        optionsButton.transform.localScale = resume.localScale;
        optionsButton.GetComponent<RectTransform>().sizeDelta = resume.GetComponent<RectTransform>().sizeDelta;

        optionsButton.GetComponent<Image>().sprite = LoadSprite(PauseSheet, 3);

        Button button = optionsButton.GetComponent<Button>();
        ClearClickEvents(button);
        UnityEventTools.AddPersistentListener(button.onClick, pause.OpenOptions);

        // ----- one standard layout for all four buttons -----
        ApplyPauseLayout(resume, optionsButton.transform, restart, quit);

        // ----- the options screen, on top of the pause menu -----
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
        panel.name = "OptionsPanel";
        panel.transform.SetAsLastSibling();

        // sit exactly on the pause menu frame (which is not at the centre of the screen)
        panel.transform.Find("Window").GetComponent<RectTransform>().anchoredPosition = new Vector2(49.19f, 1.67f);

        // the pause menu already darkens the game
        panel.transform.Find("Dim").gameObject.SetActive(false);

        panel.SetActive(false);

        SerializedObject so = new SerializedObject(pause);
        so.FindProperty("optionsMenu").objectReferenceValue = panel.GetComponent<OptionsMenu>();
        so.ApplyModifiedPropertiesWithoutUndo();

        return "pause menu: Options button + options screen added";
    }

    // =========================================================
    // PAUSE MENU LAYOUT  -  every button the same size, in one column, evenly spaced
    // =========================================================

    // The plate (the stone part of the banner, without the tassels and gems) is what the eye lines up,
    // so every button is sized so ITS PLATE is exactly this big and centred on the column.
    private const float PausePlateWidth = 372f;
    private const float PausePlateHeight = 80f;
    private const float PauseButtonSpacing = 135f;      // centre to centre
    private const float PauseButtonColumnX = 121f;      // the centre of the pause frame
    private const float PauseFirstButtonY = 130f;

    private static void ApplyPauseLayout(Transform resume, Transform options, Transform restart, Transform quit)
    {
        Transform[] buttons = { resume, options, restart, quit };

        for (int i = 0; i < buttons.Length; i++)
        {
            Sprite sprite = buttons[i].GetComponent<Image>().sprite;

            FitToPlate(buttons[i].GetComponent<RectTransform>(), sprite,
                       PausePlateWidth, PausePlateHeight,
                       PauseButtonColumnX, PauseFirstButtonY - i * PauseButtonSpacing);
        }
    }

    [MenuItem("Tools/Options Menu/Apply Pause Menu Layout")]
    public static void ApplyPauseLayoutMenu()
    {
        Debug.Log(ApplyPauseLayoutEverywhere());
    }

    public static string ApplyPauseLayoutEverywhere()
    {
        StringBuilder log = new StringBuilder();

        for (int level = 1; level <= 12; level++)
        {
            string path = "Assets/Scenes/Level " + level + ".unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = false;
            bool wasDirty = false;

            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                openedHere = true;
            }
            else
            {
                wasDirty = scene.isDirty;
            }

            string status = "skipped (no pause menu)";

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PauseMenu pause = root.GetComponentInChildren<PauseMenu>(true);

                if (pause == null)
                    continue;

                Transform resume = pause.transform.Find("Resume game");
                Transform options = pause.transform.Find("Options");
                Transform restart = pause.transform.Find("Restart the game");
                Transform quit = pause.transform.Find("Quit");

                if (resume == null || options == null || restart == null || quit == null)
                {
                    status = "skipped (a pause button is missing)";
                    break;
                }

                ApplyPauseLayout(resume, options, restart, quit);

                if (wasDirty)
                {
                    status = "layout applied IN MEMORY only (the scene had unsaved changes - please save it yourself)";
                }
                else
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    status = EditorSceneManager.SaveScene(scene) ? "layout applied and saved" : "SAVE FAILED";
                }

                break;
            }

            log.AppendLine("Level " + level + ": " + status);

            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }

        return log.ToString();
    }

    // =========================================================
    // ALIGNING BANNER BUTTONS BY THEIR PLATE
    // =========================================================

    // Finds the plate in a banner sprite: the dark grey stone part. The tassels and the gems are
    // red / gold, so they are ignored. Returns the plate's box in sprite pixels (y counted from the bottom).
    private static bool MeasurePlate(Sprite sprite, out Rect plate)
    {
        plate = new Rect();

        string texturePath = AssetDatabase.GetAssetPath(sprite.texture);
        byte[] bytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", texturePath)));

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(texture, bytes);
        Color32[] pixels = texture.GetPixels32();
        int textureWidth = texture.width;
        Object.DestroyImmediate(texture);

        int x0 = (int)sprite.rect.x;
        int y0 = (int)sprite.rect.y;
        int w = (int)sprite.rect.width;
        int h = (int)sprite.rect.height;

        int[] columnCount = new int[w];
        int[] rowCount = new int[h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color32 c = pixels[(y0 + y) * textureWidth + x0 + x];
                int max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                int min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));

                bool stone = c.a > 200 && (max - min) <= 38 && max >= 14 && max <= 150;

                if (stone)
                {
                    columnCount[x]++;
                    rowCount[y]++;
                }
            }
        }

        int strongestColumn = 0;
        int strongestRow = 0;

        for (int x = 0; x < w; x++) strongestColumn = Mathf.Max(strongestColumn, columnCount[x]);
        for (int y = 0; y < h; y++) strongestRow = Mathf.Max(strongestRow, rowCount[y]);

        int left = -1, right = -1, bottom = -1, top = -1;

        for (int x = 0; x < w; x++)
        {
            if (columnCount[x] >= strongestColumn * 0.35f)
            {
                if (left < 0) left = x;
                right = x;
            }
        }

        for (int y = 0; y < h; y++)
        {
            if (rowCount[y] >= strongestRow * 0.35f)
            {
                if (bottom < 0) bottom = y;
                top = y;
            }
        }

        if (left < 0 || bottom < 0)
            return false;

        plate = new Rect(left, bottom, right - left + 1, top - bottom + 1);

        return plate.width > 10f && plate.height > 10f;
    }

    // Sizes and places a banner button so that its PLATE is exactly plateWidth x plateHeight
    // with its centre at (centreX, centreY). (The banner art is stretched to do this, as it
    // already was; only the amount of stretch is now worked out for each banner.)
    private static void FitToPlate(RectTransform rt, Sprite sprite, float plateWidth, float plateHeight, float centreX, float centreY)
    {
        Rect plate;

        if (!MeasurePlate(sprite, out plate))
        {
            Debug.LogWarning("OptionsMenuBuilder: could not find the plate in " + sprite.name + " - its size was left alone");
            return;
        }

        float scaleX = plateWidth / plate.width;
        float scaleY = plateHeight / plate.height;

        // where the plate's centre is, compared with the sprite's centre
        float offsetX = plate.center.x - sprite.rect.width * 0.5f;
        float offsetY = plate.center.y - sprite.rect.height * 0.5f;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.sizeDelta = new Vector2(sprite.rect.width * scaleX, sprite.rect.height * scaleY);
        rt.anchoredPosition = new Vector2(centreX - offsetX * scaleX, centreY - offsetY * scaleY);
    }

    // =========================================================
    // STARTING MENU: Start / Options / Quit Game
    // =========================================================

    private const float MenuPlateWidth = 430f;
    private const float MenuPlateHeight = 96f;
    private const float MenuPlateCentreX = -15f;                    // from the centre of the screen
    private static readonly float[] MenuPlateCentreY = { -8f, -198f, -388f };    // evenly spaced, 190 apart

    private static string SetupStartingMenu(Scene scene)
    {
        Button start = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (b.name == "StartButton")
                    start = b;
            }
        }

        if (start == null)
            return "skipped (StartButton not found)";

        Sprite startSprite = start.GetComponent<Image>().sprite;
        Sprite optionsSprite = LoadSprite(MenuSheet, 3);
        Sprite quitSprite = null;

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(QuitSpritePath))
        {
            Sprite s = o as Sprite;
            if (s != null) quitSprite = s;
        }

        if (quitSprite == null)
            return "skipped (the QUIT GAME sprite was not found at " + QuitSpritePath + ")";

        Transform canvas = start.transform.parent;

        // remove what an earlier run built
        foreach (string old in new string[] { "OptionsPanel", "OptionsButton", "QuitGameButton" })
        {
            Transform found = canvas.Find(old);
            if (found != null) Object.DestroyImmediate(found.gameObject);
        }

        // Options and Quit Game start as copies of the Start button
        GameObject optionsButton = Object.Instantiate(start.gameObject, canvas);
        optionsButton.name = "OptionsButton";
        optionsButton.transform.SetSiblingIndex(start.transform.GetSiblingIndex() + 1);

        GameObject quitButton = Object.Instantiate(start.gameObject, canvas);
        quitButton.name = "QuitGameButton";
        quitButton.transform.SetSiblingIndex(optionsButton.transform.GetSiblingIndex() + 1);

        // the art
        start.GetComponent<Image>().sprite = startSprite;
        optionsButton.GetComponent<Image>().sprite = optionsSprite;
        quitButton.GetComponent<Image>().sprite = quitSprite;

        // ----- ALIGNED: every plate the same size, on one centre line, evenly spaced -----
        FitToPlate(start.GetComponent<RectTransform>(), startSprite, MenuPlateWidth, MenuPlateHeight, MenuPlateCentreX, MenuPlateCentreY[0]);
        FitToPlate(optionsButton.GetComponent<RectTransform>(), optionsSprite, MenuPlateWidth, MenuPlateHeight, MenuPlateCentreX, MenuPlateCentreY[1]);
        FitToPlate(quitButton.GetComponent<RectTransform>(), quitSprite, MenuPlateWidth, MenuPlateHeight, MenuPlateCentreX, MenuPlateCentreY[2]);

        // ----- the options screen -----
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
        panel.name = "OptionsPanel";
        panel.transform.SetAsLastSibling();
        panel.SetActive(false);

        OptionsMenu menu = panel.GetComponent<OptionsMenu>();

        // ----- what the buttons do -----
        Button optionsClick = optionsButton.GetComponent<Button>();
        ClearClickEvents(optionsClick);                              // it was a copy of "start the game"
        UnityEventTools.AddPersistentListener(optionsClick.onClick, menu.Open);

        QuitGameButton quit = quitButton.AddComponent<QuitGameButton>();
        Button quitClick = quitButton.GetComponent<Button>();
        ClearClickEvents(quitClick);
        UnityEventTools.AddPersistentListener(quitClick.onClick, quit.Quit);

        return "starting menu: Start / Options / Quit Game, plates " + MenuPlateWidth + " x " + MenuPlateHeight + ", aligned + options screen";
    }
}
