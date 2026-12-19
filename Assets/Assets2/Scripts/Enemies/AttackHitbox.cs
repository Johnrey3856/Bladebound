using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    public int damage = 20;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        other.SendMessage(
            "TakeDamage",
            (float)damage,
            SendMessageOptions.DontRequireReceiver
        );
    }
}