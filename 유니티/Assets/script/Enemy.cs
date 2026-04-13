using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float startHealth = 100f;
    private float health;
    public int worth = 50; // 죽었을 때 주는 돈

    void Start()
    {
        health = startHealth;
    }

    public void TakeDamage(float amount)
    {
        health -= amount;

        if (health <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        // 여기서 인벤토리/경제 시스템에 돈을 추가하는 로직을 넣으세요
        // PlayerStats.Money += worth; 

        Destroy(gameObject);
    }
}
