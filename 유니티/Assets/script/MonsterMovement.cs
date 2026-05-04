using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public float speed = 10f;
    public int pathIndex = 0; // 스포너가 0 또는 1로 설정해 줌
    private Transform target;
    private int waypointIndex = 0;

    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // 경로 데이터 세팅 시도
        TrySetTarget();
    }

    void TrySetTarget()
    {
        // pathIndex(소환 지점 번호)에 따라 1번 또는 2번 경로 배열을 가져옵니다.
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (currentPath != null && currentPath.Length > 0)
        {
            target = currentPath[0];
            Debug.Log($"[Monster] 경로 {pathIndex + 1}의 첫 번째 타겟 설정 완료. 위치: {target.position}");
        }
        else
        {
            // 아직 웨이포인트 데이터가 초기화되지 않았다면 0.1초 뒤 재시도
            Invoke("TrySetTarget", 0.1f);
        }
    }

    void Update()
    {
        // 타겟이 없으면 이동하지 않고 대기
        if (target == null) return;

        // 수평 이동 방향 계산
        Vector3 targetPos = new Vector3(target.position.x, transform.position.y, target.position.z);
        Vector3 dir = targetPos - transform.position;

        // 1. 이동
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        // 2. 부드러운 회전
        if (dir != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }

        // 3. 도착 판정
        if (Vector3.Distance(transform.position, targetPos) <= 0.5f)
        {
            GetNextWaypoint();
        }
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        // 마지막 지점에 도달했는지 확인
        if (waypointIndex >= currentPath.Length - 1)
        {
            Destroy(gameObject); // 중앙 도달 시 삭제
            return;
        }

        waypointIndex++;
        target = currentPath[waypointIndex];
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal"))
        {
            Destroy(gameObject);
        }
    }
}

