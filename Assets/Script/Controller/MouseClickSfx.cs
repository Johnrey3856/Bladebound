using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =============================================================
// MOUSE CLICK SFX
//
// Plays a click sound when a UI BUTTON is clicked (menus, pause menu, hero
// select ...). Clicking the world / attacking does NOT make this sound.
// Starts by itself and survives scene changes. Volume follows the SFX volume
// of the options menu. The sound is the clip in Resources/UiSfxLibrary
// (Audio/music/MOUSE).
// =============================================================

public class MouseClickSfx : MonoBehaviour
{
    private static MouseClickSfx instance;
    private AudioSource source;
    private UiSfxLibrary library;
    private float lastPlay = -1f;

    private static readonly List<RaycastResult> hits = new List<RaycastResult>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;

        GameObject go = new GameObject("Mouse Click SFX");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MouseClickSfx>();
    }

    private void Awake()
    {
        library = Resources.Load<UiSfxLibrary>("UiSfxLibrary");
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
    }

    private void Update()
    {
        Mouse m = Mouse.current;
        if (m == null || library == null || library.mouseClick == null) return;

        if (!m.leftButton.wasPressedThisFrame) return;

        // only a click on a button makes the sound (not attacking, not clicking the world)
        if (!OverButton(m.position.ReadValue())) return;

        // never stack two clicks on top of each other
        if (Time.unscaledTime - lastPlay < 0.04f) return;
        lastPlay = Time.unscaledTime;

        source.PlayOneShot(library.mouseClick, Mathf.Clamp01(GameAudio.SfxVolume));
    }

    // is the pointer on a clickable UI button / toggle / slider?
    private static bool OverButton(Vector2 screenPos)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return false;

        PointerEventData data = new PointerEventData(es);
        data.position = screenPos;
        hits.Clear();
        es.RaycastAll(data, hits);

        for (int i = 0; i < hits.Count; i++)
        {
            Selectable s = hits[i].gameObject.GetComponentInParent<Selectable>();
            if (s != null && s.IsActive() && s.IsInteractable()) return true;
        }

        return false;
    }
}
