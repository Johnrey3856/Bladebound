using UnityEngine;

// A small green "+30" that floats up from the warrior when he heals from a kill.
public class HealPopup : MonoBehaviour
{
    private const float Duration = 1.1f;
    private float age;
    private TextMesh text;
    private Vector3 start;

    public static void Show(Transform target, int amount)
    {
        if (target == null)
            return;

        GameObject go = new GameObject("Heal Popup");
        go.transform.position = target.position + new Vector3(0f, 1.6f, 0f);

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = "+" + amount;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.fontSize = 64;
        tm.characterSize = 0.08f;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.35f, 1f, 0.45f, 1f);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.sortingOrder = 700;

        HealPopup p = go.AddComponent<HealPopup>();
        p.text = tm;
        p.start = go.transform.position;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age / Duration);

        transform.position = start + new Vector3(0f, k * 1.4f, 0f);

        if (text != null)
        {
            Color c = text.color;
            c.a = 1f - k * k;
            text.color = c;
        }

        if (age >= Duration)
            Destroy(gameObject);
    }
}
