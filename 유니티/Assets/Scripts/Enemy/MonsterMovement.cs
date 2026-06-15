using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 정의 : 적 몬스터의 웨이포인트 기반 경로 이동, 지면 높이 보정, 중간 스폰 레일 튕김 버그가 완치된 최종 주행 엔진
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 및 지면 설정")]
    public int pathIndex = 0;
    public LayerMask groundMask;
    public float groundOffset = 0.1f;

    private Transform target;
    private int waypointIndex = 0;
    private Enemy enemyStats;
    private float airHeight = 5.0f;

    private bool isDashing = false;
    private float currentDashMultiplier = 1f;

    // ★ [버그 완치용 핵심 핵심 방어선 변수]
    // 부모가 세팅한 인덱스를 무력화하는 Start 초기화 공격을 차단하는 플래그입니다.
    private bool isWaypointInitialized = false;

    void Start()
    {
        enemyStats = GetComponent<Enemy>();
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }

        // ★ [핵심 보정 선로]: 중간 스폰 개체가 아니어서 초기화가 안 된 태생 유닛만 0번 입구 정렬을 개시합니다.
        if (!isWaypointInitialized)
        {
            TrySetTarget();
        }
    }

    void TrySetTarget()
    {
        if (this == null || gameObject == null) return;
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (currentPath != null && currentPath.Length > 0)
        {
            waypointIndex = Mathf.Clamp(waypointIndex, 0, currentPath.Length - 1);
            target = currentPath[waypointIndex];
            if (target == null) return;

            float startY = (enemyStats != null && enemyStats.isAir) ? airHeight : target.position.y;
            transform.position = new Vector3(target.position.x, startY, target.position.z);
        }
        else Invoke("TrySetTarget", 0.1f);
    }

    void Update()
    {
        if (target == null || enemyStats == null) return;

        // 1. 실시간 지면 레이캐스트 고도 정산
        float targetY = enemyStats.isAir ? airHeight : (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f, groundMask) ? hit.point.y + groundOffset : target.position.y);
        Vector3 targetPos = new Vector3(target.position.x, targetY, target.position.z);

        // 2. 속도 스케일 정산 (원본 스탯 vs 진화 4.5배 돌격 가속 스피드)
        float finalSpeed = isDashing ? enemyStats.moveSpeed * currentDashMultiplier : enemyStats.GetCurrentSpeed();

        // 3. 선로 레일 고수형 주행 이동
        transform.position = Vector3.MoveTowards(transform.position, targetPos, finalSpeed * Time.deltaTime);

        // 4. ★ [경로도 시선 이탈 버그 완치]: 대쉬 중에도 예리하게 트랙 궤도를 정면 사수하도록 상시 회전 가동 (평면화 동기화)
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;

        if (dir.magnitude > 0.05f)
        {
            Quaternion lookRot = Quaternion.LookRotation(dir);
            // 대쉬 시 회전력을 2.5배 가속하여 옆걸음질 현상을 원천 삭제합니다.
            float rotateSpeed = isDashing ? 25f : 10f;
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * rotateSpeed);
        }

        // 5. 다음 웨이포인트 갱신 마디 연산 (가속 이탈 탈선 방지 마진 마찰 계수 업)
        if (Vector3.Distance(transform.position, targetPos) <= 0.25f)
        {
            GetNextWaypoint();
        }
    }

    public void TriggerDash(float dashMultiplier, float duration)
    {
        if (this == null || gameObject == null || !gameObject.activeInHierarchy) return;
        StartCoroutine(DashRoutine(dashMultiplier, duration));
    }

    IEnumerator DashRoutine(float dashMultiplier, float duration)
    {
        isDashing = true;
        currentDashMultiplier = dashMultiplier;
        yield return new WaitForSeconds(duration);
        isDashing = false;
        currentDashMultiplier = 1f;
    }

    public int GetWaypointIndex() => waypointIndex;

    /// <summary>
    /// ★ [선로 이탈 해킹 완치 함수]: 새끼 개체가 스폰되는 즉시 부모의 선로 마디 번호를 완벽히 정착 락온시킵니다.
    /// </summary>
    public void SetWaypointIndex(int index)
    {
        waypointIndex = index;
        isWaypointInitialized = true; // 비동기 Start의 입구 초기화 공격을 수동 무력화 처리

        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath != null && waypointIndex < currentPath.Length)
        {
            target = currentPath[waypointIndex];
        }
    }

    void GetNextWaypoint()
    {
        Transform[] currentPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (currentPath == null) return;

        if (waypointIndex >= currentPath.Length - 1)
        {
            if (GameManager.instance != null) GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
            Destroy(gameObject);
            return;
        }
        waypointIndex++;
        target = currentPath[waypointIndex];
    }
}