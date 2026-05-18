using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정")]
    public int pathIndex = 0;

    private Transform target;
    private int waypointIndex = 0;
    private Enemy enemyStats;
    private float airHeight = 5.0f;

    void Start()
    {
        enemyStats = GetComponent<Enemy>();
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        TrySetTarget();
    }

    void TrySetTarget()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath != null && currentPath.Length > 0)
        {
            target = currentPath[0];
            float startY = (enemyStats != null && enemyStats.isAir) ? airHeight : target.position.y;
            transform.position = new Vector3(target.position.x, startY, target.position.z);
        }
        else Invoke("TrySetTarget", 0.1f);
    }

    void Update()
    {
        if (target == null || enemyStats == null) return;

        float targetY = (enemyStats.isAir) ? airHeight : target.position.y;
        Vector3 targetPos = new Vector3(target.position.x, targetY, target.position.z);

        transform.position = Vector3.MoveTowards(transform.position, targetPos, enemyStats.moveSpeed * Time.deltaTime);

        Vector3 dir = targetPos - transform.position;
        if (dir.magnitude > 0.1f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);

        if (Vector3.Distance(transform.position, targetPos) <= 0.1f) GetNextWaypoint();
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        // ★ 목적지 기지 중앙 완주 처리 구역
        if (waypointIndex >= currentPath.Length - 1)
        {
            if (GameManager.instance != null)
            {
                // 적 고유의 엑셀 데이터상 기지 공격력(Attack) 수치를 대입하여 기지 피격 유도
                int dmg = (enemyStats != null) ? enemyStats.attackPower : 1;
                GameManager.instance.TakeBaseDamage(dmg);
            }
            Destroy(gameObject);
            return;
        }

        waypointIndex++;
        target = currentPath[waypointIndex];
    }
}