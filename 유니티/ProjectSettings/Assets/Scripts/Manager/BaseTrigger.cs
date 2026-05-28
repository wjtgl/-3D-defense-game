using UnityEngine;

public class BaseTrigger : MonoBehaviour
{
    // 무언가 내 트리거 콜라이더 영역 안으로 들어왔을 때 유니티가 자동 호출
    void OnTriggerEnter(Collider other)
    {
        // 부딪힌 오브젝트의 태그가 "Enemy" 인지 확인
        if (other.CompareTag("Enemy"))
        {
            // 1. 기지 체력 감소 명령
            if (GameManager.instance != null)
            {
                GameManager.instance.TakeBaseDamage(1);
            }

            // 2. 부딪힌 적 오브젝트를 즉시 파괴
            Destroy(other.gameObject);

            Debug.Log($"<color=red>적 {other.name}이(가) 기지를 통과하여 파괴되었습니다!</color>");
        }
    }
}
