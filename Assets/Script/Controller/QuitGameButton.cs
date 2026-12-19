using UnityEngine;

// =============================================================
// QUIT GAME BUTTON  (starting menu)
//
// Put this on a button and point its OnClick at Quit().
//
//   - In a built game: closes the game.
//   - In the Unity editor: stops play mode (Application.Quit does
//     nothing in the editor, so this is how you can test it).
//   - Your sound settings are saved before the game closes.
//   - On WebGL a browser game cannot close itself, so the button
//     hides itself there instead of doing nothing when clicked.
// =============================================================

public class QuitGameButton : MonoBehaviour
{
    private void Start()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
            gameObject.SetActive(false);
    }

    public void Quit()
    {
        // make sure the music / SFX volumes are written to disk
        GameAudio.Save();
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
