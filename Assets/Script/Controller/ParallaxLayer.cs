using UnityEngine;

// =============================================================
// PARALLAX LAYER
//
// Makes a background follow the camera more slowly than the world
// moves, which makes it look far away and gives the level depth.
//
//   factor   1 = moves exactly with the camera (looks glued to the screen)
//            0 = does not move (looks like part of the level)
//            0.85 = distant sky
//
// "referenceCamera" is where the camera is when the player starts;
// the layer is centred on the screen at that moment.
// =============================================================

public class ParallaxLayer : MonoBehaviour
{
    public Vector2 factor = new Vector2(0.85f, 0.9f);

    [Tooltip("Where the camera is at the start of the level.")]
    public Vector2 referenceCamera;

    private Transform cam;
    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;

        if (Camera.main != null)
            cam = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main != null)
                cam = Camera.main.transform;

            return;
        }

        Vector2 moved = (Vector2)cam.position - referenceCamera;

        transform.position = startPosition + new Vector3(moved.x * factor.x, moved.y * factor.y, 0f);
    }
}
