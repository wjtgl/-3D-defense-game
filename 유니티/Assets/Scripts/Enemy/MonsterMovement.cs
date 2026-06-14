using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 정의 : 적 몬스터의 웨이포인트 기반 경로 이동, 기지 침공 피해, 진화 대쉬 돌격 기믹을 담당하는 스크립트
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정")]

    [Header("지면 보정 설정")]
    public LayerMask groundMask; // Inspector에서 Ground 레이어 설정
    public float groundOffset = 0.1f; // 지면에서 띄우는 높이

    // 0 = path1Points, 1 = path2Points (Waypoints에서 관리)
    public int pathIndex = 0;

    private Transform target;       // 현재 향하고 있는 웨이포인트
    private int waypointIndex = 0;  // 현재 웨이포인트 인덱스
    private Enemy enemyStats;       // 이동 속도, 공중 여부, 기지 피해량 스탯 참조용
    private float airHeight = 5.0f; // 공중 유닛의 고정 Y 높이

    private bool isDashing = false; // 대쉬 작동 중 경로 차단 오버라이드 플래그

    void Start()
    {
        enemyStats = GetComponent<Enemy>();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }

        TrySetTarget();
    }

    void TrySetTarget()
    {
        if (this == null || gameObject == null) return;

        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (currentPath != null && currentPath.Length > 0)
        {
            target = currentPath[0];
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
        if (target == null || enemyStats == null) return;
        if (isDashing) return;

        float targetY;

        if (enemyStats.isAir)
        {
            // 공중 유닛은 고정 높이 유지
            targetY = airHeight;
        }
        else
        {
            // 지상 유닛: 현재 위치 아래로 Raycast해서 지면 높이 보정
            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f, groundMask))
                targetY = hit.point.y + groundOffset;
            else
                targetY = target.position.y;
        }

        Vector3 targetPos = new Vector3(target.position.x, targetY, target.position.z);

        transform.position = Vector3.MoveTowards(transform.position, targetPos, enemyStats.GetCurrentSpeed() * Time.deltaTime);

        Vector3 dir = new Vector3(target.position.x, targetY, target.position.z) - transform.position;
        if (dir.magnitude > 0.1f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);

        if (Vector3.Distance(transform.position, targetPos) <= 0.1f) GetNextWaypoint();
    }

    /// <summary>
    /// ★ [진화 연출용 돌격 제어 엔진]: 웜 기믹 1번 격발 시 정면 방향으로 탄일형 가속 돌격을 먹입니다.
    /// </summary>
    public void TriggerDash(float dashMultiplier, float duration)
    {
        if (this == null || gameObject == null || !gameObject.activeInHierarchy) return;
        StartCoroutine(DashRoutine(dashMultiplier, duration));
    }

    IEnumerator DashRoutine(float dashMultiplier, float duration)
    {
        isDashing = true;
        float elapsed = 0f;

        float dashSpeed = enemyStats.moveSpeed * dashMultiplier;
        Vector3 dashDirection = transform.forward; // 현재 웜 정면 시선 벡터 박제

        while (elapsed < duration)
        {
            if (this == null || gameObject == null) yield break;

            transform.position += dashDirection * dashSpeed * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }

        isDashing = false;

        // 돌격 기동으로 인해 경로 궤도를 살짝 이탈했을 수 있으므로 최적 접점 웨이포인트를 찾아 선로를 재보정합니다.
        RealignToClosestWaypoint();
    }

    void RealignToClosestWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null || currentPath.Length == 0) return;

        float minDistance = Mathf.Infinity;
        int closestIndex = waypointIndex;

        for (int i = waypointIndex; i < currentPath.Length; i++)
        {
            if (currentPath[i] == null) continue;
            float dist = Vector3.Distance(transform.position, currentPath[i].position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closestIndex = i;
            }
        }

        waypointIndex = closestIndex;
        target = currentPath[waypointIndex];
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        // 마지막 웨이포인트 도달 시 = 기지 침공 연산 성공 처리
        if (waypointIndex >= currentPath.Length - 1)
        {
            if (GameManager.instance != null)
            {
                int realBaseDamage = (enemyStats != null) ? enemyStats.baseDamage : 10;
                if (realBaseDamage <= 0) realBaseDamage = 1;

                GameManager.instance.TakeBaseDamage(realBaseDamage);
                Debug.Log($"<color=red><b>[기지 침공 발생]</b></color> {gameObject.name} 기지 도달 피해: -{realBaseDamage} HP");
            }

            Destroy(gameObject);
            return;
        }

        waypointIndex++;
        target = currentPath[waypointIndex];
    }
}