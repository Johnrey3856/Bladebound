using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =============================================================
// SCREEN FIT
//
// Makes the game look right on any screen (PC monitors, browser windows).
// The game is designed for 16:9 (1920 x 1080). It starts by itself, survives
// scene changes and does two things:
//
//  1. UI: every overlay canvas scales with the screen against 1920 x 1080
//     and always FITS (it never goes off-screen on narrow or wide windows).
//
//  2. Game view: the picture is always exactly 16:9.
//        narrower than 16:9 (4:3, 16:10 ...)  -> black bars top and bottom
//        wider than 16:9 (ultrawide)          -> black bars left and right
//     so the level is never cut off or stretched, on any monitor.
//
// For testing: set ScreenFit.TestAspect to a width/height value (0 = real screen).
// =============================================================

public class ScreenFit : MonoBehaviour
{
    public const float DesignAspect = 16f / 9f;

    public static float TestAspect = 0f;

    private static ScreenFit instance;
    private Camera backdrop;
    private float nextScan;
    private int lastW, lastH;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;

        GameObject go = new GameObject("Screen Fit");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenFit>();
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
        Apply();
    }

    private void Update()
    {
        bool resized = Screen.width != lastW || Screen.height != lastH;

        if (!resized && Time.unscaledTime < nextScan && TestAspect <= 0f) return;

        nextScan = Time.unscaledTime + 0.5f;
        lastW = Screen.width;
        lastH = Screen.height;
        Apply();
    }

    private static float ScreenAspect()
    {
        if (TestAspect > 0f) return TestAspect;
        return Screen.height > 0 ? (float)Screen.width / Screen.height : DesignAspect;
    }

    // the part of the screen the game is drawn in (0..1): always exactly 16:9, centred
    public static Rect GameRect()
    {
        float a = ScreenAspect();

        if (a < DesignAspect)
        {
            float h = a / DesignAspect;
            return new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        if (a > DesignAspect)
        {
            float w = DesignAspect / a;
            return new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }

        return new Rect(0f, 0f, 1f, 1f);
    }

    public void Apply()
    {
        ApplyCanvases();
        ApplyCameras();
    }

    private void ApplyCanvases()
    {
        float a = ScreenAspect();
        float match = a >= DesignAspect ? 1f : 0f;   // fit: keep the whole 1920 x 1080 layout on screen

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];

            if (c == null || !c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay)
                continue;

            CanvasScaler s = c.GetComponent<CanvasScaler>();

            if (s == null)
                s = c.gameObject.AddComponent<CanvasScaler>();

            if (s.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                s.referenceResolution = new Vector2(1920f, 1080f);
                s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            }

            s.matchWidthOrHeight = match;
        }
    }

    private void ApplyCameras()
    {
        Rect r = GameRect();
        bool bars = r.width < 0.999f || r.height < 0.999f;

        if (bars) EnsureBackdrop(); else if (backdrop != null) backdrop.gameObject.SetActive(false);

        if (bars && backdrop != null) backdrop.gameObject.SetActive(true);

        Camera[] cams = Camera.allCamerasCount > 0 ? Camera.allCameras : new Camera[0];

        for (int i = 0; i < cams.Length; i++)
        {
            Camera cam = cams[i];

            if (cam == null || cam == backdrop || cam.targetTexture != null)
                continue;

            cam.rect = r;
        }
    }

    // draws the black bars (clears the whole screen before the game cameras draw)
    private void EnsureBackdrop()
    {
        if (backdrop != null) return;

        GameObject go = new GameObject("Screen Fit Bars");
        go.transform.SetParent(transform, false);
        backdrop = go.AddComponent<Camera>();
        backdrop.clearFlags = CameraClearFlags.SolidColor;
        backdrop.backgroundColor = Color.black;
        backdrop.cullingMask = 0;
        backdrop.depth = -100f;
        backdrop.orthographic = true;
        backdrop.useOcclusionCulling = false;
        backdrop.allowHDR = false;
        backdrop.allowMSAA = false;
    }
}
