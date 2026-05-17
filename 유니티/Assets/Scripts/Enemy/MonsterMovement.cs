using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정")]
    public int pathIndex = 0;

    private Transform target;
    private int waypointIndex = 0;
    private Enemy enemyStats;
    private float airHeight = 5.0f; // 공중 적 높이

    void Start()
    {
        enemyStats = GetComponent<Enemy>();

        // Rigidbody 설정 강제 적용
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        TrySetTarget();
    }

    void TrySetTarget()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (currentPath != null && currentPath.Length > 0)
        {
            target = currentPath[0];

            // 소환 위치 보정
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
        if (target == null || enemyStats == null) return;

        // Y축 높이 결정
        float targetY = (enemyStats.isAir) ? airHeight : target.position.y;
        Vector3 targetPos = new Vector3(target.position.x, targetY, target.position.z);

        // MoveTowards로 오차 없는 이동
        transform.position = Vector3.MoveTowards(transform.position, targetPos, enemyStats.moveSpeed * Time.deltaTime);

        // 회전
        Vector3 dir = targetPos - transform.position;
        if (dir.magnitude > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
        }

        // 웨이포인트 전환
        if (Vector3.Distance(transform.position, targetPos) <= 0.1f)
        {
            GetNextWaypoint();
        }
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        if (waypointIndex >= currentPath.Length - 1)
        {
            Destroy(gameObject);
            return;
        }

        waypointIndex++;
        target = currentPath[waypointIndex];
    }
}

