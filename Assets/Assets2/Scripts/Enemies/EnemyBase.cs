using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] protected float maxHealth = 30f;

    protected float currentHealth;

    protected virtual void Start()
    {
        currentHealth = maxHealth;
    }

    public virtual void TakeDamage(float damage)
    {
        currentHealth -= damage;

        Debug.Log(gameObject.name + " took " + damage + " damage.");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        Debug.Log(gameObject.name + " died.");

        EnemyCorpse.Leave(gameObject);   // the body stays on the platform
    }
}