using System.Collections;
using UnityEngine;

// 정의 : 적 몬스터의 웨이포인트 기반 경로 이동을 담당하는 스크립트
// 각 적 프리팹에 붙이고, pathIndex로 어떤 경로를 따를지 지정
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정")]
    // 0 = path1Points, 1 = path2Points (Waypoints에서 관리)
    public int pathIndex = 0;

    private Transform target;       // 현재 향하고 있는 웨이포인트
    private int waypointIndex = 0;  // 현재 웨이포인트 인덱스
    private Enemy enemyStats;       // 이동 속도, 공중 여부 등 스탯 참조용
    private float airHeight = 5.0f; // 공중 유닛의 고정 Y 높이

    void Start()
    {
        // Enemy 컴포넌트 캐싱
        enemyStats = GetComponent<Enemy>();

        // Rigidbody가 있으면 물리 비활성화 (경로 이동과 충돌 방지)
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }

        // 첫 번째 웨이포인트 탐색 시작
        TrySetTarget();
    }

    void TrySetTarget()
    {
        if (this == null || gameObject == null) return;

        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (currentPath != null && currentPath.Length > 0)
        {
            target = currentPath[0];

            // target이 파괴된 경우 방어
            if (target == null) return;

            float startY = (enemyStats != null && enemyStats.isAir) ? airHeight : target.position.y;
            transform.position = new Vector3(target.position.x, startY, target.position.z);
        }
        else
        {
            Invoke("TrySetTarget", 0.1f);
        }
    }

    void Update()
    {
        // 타겟이나 스탯이 없으면 이동 중단
        if (target == null || enemyStats == null) return;

        // 공중 유닛은 Y축 고정, 지상 유닛은 웨이포인트 Y값 따라감
        float targetY = (enemyStats.isAir) ? airHeight : target.position.y;
        Vector3 targetPos = new Vector3(target.position.x, targetY, target.position.z);

        // 이동 속도에 맞춰 웨이포인트 방향으로 이동
        transform.position = Vector3.MoveTowards(transform.position, targetPos, enemyStats.moveSpeed * Time.deltaTime);

        // 이동 방향으로 부드럽게 회전
        Vector3 dir = targetPos - transform.position;
        if (dir.magnitude > 0.1f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);

        // 웨이포인트 도달 시 다음 웨이포인트로 전환
        if (Vector3.Distance(transform.position, targetPos) <= 0.1f) GetNextWaypoint();
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        // 마지막 웨이포인트 도달 시 = 기지 공격 후 제거
        if (waypointIndex >= currentPath.Length - 1)
        {
            if (GameManager.instance != null)
            {
                // CSV 데이터의 attackPower 수치만큼 기지에 피해를 줌
                int dmg = (enemyStats != null) ? enemyStats.attackPower : 1;
                GameManager.instance.TakeBaseDamage(dmg);
            }
            Destroy(gameObject);
            return;
        }

        // 다음 웨이포인트로 인덱스 증가 후 타겟 갱신
        waypointIndex++;
        target = currentPath[waypointIndex];
    }
}