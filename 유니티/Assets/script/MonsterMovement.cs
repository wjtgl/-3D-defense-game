using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public float speed = 10f;
    private Transform target;
    private int waypointIndex = 0;

    void Start()
    {
        // 물리 엔진에 의해 몬스터가 튀어나가는 현상 방지
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // [수정된 부분]: Waypoints.points를 참조할 때 오타를 수정했습니다.
        if (Waypoints.points != null && Waypoints.points.Length > 0)
        {
            target = Waypoints.points[0];
        }
        else
        {
            Debug.LogError("에러: Waypoints 데이터가 비어있습니다! Waypoints 스크립트가 붙은 오브젝트가 씬에 있는지 확인하세요.");
        }
    }

    void Update()
    {
        if (target == null) return;

        // 1. 수평 이동 방향 계산 (높이 차이 무시)
        Vector3 targetPos = new Vector3(target.position.x, transform.position.y, target.position.z);
        Vector3 dir = targetPos - transform.position;

        // 2. 이동 실행
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        // 3. 부드러운 회전 (몬스터가 진행 방향을 바라보게 함)
        if (dir != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }

        // 4. 도착 판정 (거리를 0.5f로 넉넉하게 설정하여 부드럽게 전환)
        if (Vector3.Distance(transform.position, targetPos) <= 0.5f)
        {
            GetNextWaypoint();
        }
    }

    void GetNextWaypoint()
    {
        // 마지막 웨이포인트인지 확인
        if (waypointIndex >= Waypoints.points.Length - 1)
        {
            EndPath();
            return;
        }

        waypointIndex++; // 다음 인덱스로 증가
        target = Waypoints.points[waypointIndex];

        Debug.Log("다음 웨이포인트로 이동 중: " + waypointIndex);
    }

    void EndPath()
    {
        // 여기에 기지 체력 감소 로직을 추가할 수 있습니다.
        Debug.Log("몬스터가 끝까지 도달했습니다!");
        Destroy(gameObject);
    }

    // 골(Goal) 지점이나 다른 트리거에 닿았을 때 삭제 처리
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal"))
        {
            Destroy(gameObject);
        }
    }
}
