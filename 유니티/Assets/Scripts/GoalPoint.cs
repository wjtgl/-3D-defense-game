using UnityEngine;

public class GoalPoint : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        // Enemy 태그를 가진 몬스터가 중앙에 닿으면 삭제
        if (other.CompareTag("Enemy"))
        {
            Destroy(other.gameObject);
        }
    }
}
