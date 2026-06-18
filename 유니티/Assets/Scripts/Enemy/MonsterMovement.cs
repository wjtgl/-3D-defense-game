using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의 : 유니티 AI의 지름길 최단거리 뇌절을 완전히 차단하고, 배치된 Waypoints 상자들을 순서대로 밟으며 CSV 정속으로만 전진시키는 최종 완결 엔진
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정 (노선 분리용)")]
    public int pathIndex = 0;

    private NavMeshAgent agent;
    private int waypointIndex = 0;
    private Enemy enemyStats;
    private List<Transform> cleanPath = new List<Transform>();
    private bool isDashing = false;
    private bool isReadyToNavigate = false;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();

        if (agent != null)
        {
            agent.updateUpAxis = false;
            agent.updateRotation = false; // 내비메쉬 자체 회전 튕김을 끄고 코드로 부드럽게 마감
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; // 몹들끼리 밀치기 차단
            agent.enabled = false;
        }

        Collider col = GetComponent<Collider>();
        if (col != null) { col.isTrigger = true; }
    }

    void Start()
    {
        StartCoroutine(SafeWarpAndStartRoutine());
    }

    IEnumerator SafeWarpAndStartRoutine()
    {
        yield return new WaitForSeconds(0.05f);

        // 부모 스폰포인트 정보에서 리얼 자식 노드 배열을 순서대로 순정 수집합니다.
        Transform[] rawPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        cleanPath.Clear();

        if (rawPath != null)
        {
            foreach (Transform t in rawPath)
            {
                if (t != null)
                {
                    cleanPath.Add(t);
                }
            }
        }

        Vector3 spawnPosition = transform.position;

        // [소환 지점 오차 박멸] 0번째 웨이포인트(시작점) 한가운데 정확히 고정 스폰
        if (cleanPath.Count > 0 && cleanPath[0] != null)
        {
            waypointIndex = 0;
            spawnPosition = cleanPath[waypointIndex].position;
        }

        transform.position = spawnPosition;
        yield return null;

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(spawnPosition);
        }

        yield return null;

        // 첫 번째 타겟인 다음 순번 웨이포인트 상자를 정조준합니다.
        SetNextTargetWaypoint();
        isReadyToNavigate = true;
    }

    void Update()
    {
        if (!isReadyToNavigate || enemyStats == null || agent == null || !agent.isOnNavMesh || cleanPath.Count == 0) return;

        // CSV 테이블에 기획자님이 입력하신 고유 스피드를 매 프레임 정직하게 주입
        UpdateAgentSpeed();

        // ★ [기획자님 주문 사양: 붉은 선로 일직선 및 곡선 정중앙 강제 도킹 연산]
        // 유니티 AI의 뇌절 경로를 완벽히 덮어쓰고, 현재 향하고 있는 웨이포인트 상자의 실물 중심선 좌표만 바라보게 핏을 맞춥니다.
        Vector3 targetPos = cleanPath[waypointIndex].position;
        Vector3 currentPos = transform.position;

        // X, Z 축 평면상에서 쏠림 현상을 자석처럼 꽉 붙들어 중심선으로 수렴시킵니다.
        Vector3 targetCenter = new Vector3(targetPos.x, currentPos.y, targetPos.z);

        // 내비메쉬 기본 전진 연산과 연동하여 흔들림 없이 정중앙 골조만 타게 고정 (감도 6.0f)
        transform.position = Vector3.Lerp(currentPos, targetCenter, Time.deltaTime * 6.0f);

        // [순차적 목적지 도달 체크] 다음 상자 반경에 완전히 들어왔는지 기하학적으로 체크
        float distanceToTarget = Vector3.Distance(new Vector3(currentPos.x, 0, currentPos.z), new Vector3(targetPos.x, 0, targetPos.z));
        if (distanceToTarget < 0.3f)
        {
            waypointIndex++;
            if (waypointIndex >= cleanPath.Count)
            {
                // 모든 웨이포인트를 무사히 돌고 최종 종점에 도달했을 때만 소멸 정산 격발!
                OnReachGoal();
            }
            else
            {
                // 다음 순번 상자로 타겟 체인지하여 일직선 유도
                SetNextTargetWaypoint();
            }
        }

        // 주행 정방향 바라보기 회전 마감
        if (agent.velocity.sqrMagnitude > 0.05f)
        {
            Vector3 lookDir = agent.velocity.normalized;
            lookDir.y = 0;
            if (lookDir != Vector3.zero)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 12.0f);
            }
        }
    }

    void SetNextTargetWaypoint()
    {
        if (agent == null || !agent.isOnNavMesh || waypointIndex >= cleanPath.Count) return;
        // 유니티 AI에게 지름길 파지 말고 바로 앞 상자로만 가라고 내비게이션 락온을 겁니다.
        agent.SetDestination(cleanPath[waypointIndex].position);
    }

    void UpdateAgentSpeed()
    {
        if (agent == null || enemyStats == null || !agent.isOnNavMesh) return;

        // 수동 수치 원천 배제 ➡️ CSV 마스터 데이터에서 moveSpeed 가져오기 완료
        float csvBaseSpeed = isDashing ? enemyStats.moveSpeed * 4.5f : enemyStats.GetCurrentSpeed();

        agent.speed = csvBaseSpeed;
        agent.angularSpeed = 720f;  // 코너링 정렬 속도
        agent.acceleration = 20f;   // 급출발/순간이동 부스터 현상을 완벽하게 억제하는 고정 브레이크 가속도
    }

    private void OnTriggerEnter(Collider other)
    {
        // 이제 트리거 충돌로 삭제되는 타이밍은 정석대로 주행이 완전히 완료되었을 때만 처리하므로 여기선 예외 안전 보장 처리합니다.
        if (other.CompareTag("Goal") && waypointIndex >= cleanPath.Count - 1)
        {
            OnReachGoal();
        }
    }

    public void TriggerDash(float dashMultiplier, float duration)
    {
        if (this == null || gameObject == null || !gameObject.activeInHierarchy) return;
        StartCoroutine(DashRoutine(duration));
    }

    IEnumerator DashRoutine(float duration)
    {
        isDashing = true;
        yield return new WaitForSeconds(duration);
        isDashing = false;
    }

    public int GetWaypointIndex() => waypointIndex;
    public void SetWaypointIndex(int index) { }

    void OnReachGoal()
    {
        isReadyToNavigate = false;

        if (GameManager.instance != null && !GameManager.instance.isGameOver)
        {
            GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
            Debug.Log($"<color=lime><b>[디펜스 노선 마스터 완결]</b></color> CSV 속도로 정중앙 선로만 일직선 웅장하게 타고 완벽히 골인 정산되었습니다.");
        }
        Destroy(gameObject);
    }
}