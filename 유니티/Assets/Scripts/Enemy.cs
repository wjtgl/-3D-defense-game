using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float health = 100f;
    public int moneyValue = 50; // 죽었을 때 주는 골드

    // 총알이 트리거로 설정되어 있을 때 호출됨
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
        // 여기에 사망 파티클이나 효과음 추가
        Debug.Log("몬스터 처치!");
        Destroy(gameObject);
    }
}
