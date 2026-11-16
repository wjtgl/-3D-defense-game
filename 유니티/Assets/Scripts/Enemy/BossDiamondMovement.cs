
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(MonsterMovement))]
public class BossDiamondMovement : MonoBehaviour
{
    [Header("보스 이동 포인트")]
    [Tooltip("씬에서 자동으로 찾습니다. 비워둬도 됩니다.")]
    [SerializeField]
    private Transform[] diamondPoints;

    [Tooltip("씬에 부모가 있다면 해당 이름으로 검색")]
    [SerializeField]
    private string waypointParentName =
        "BossDiamondWaypoints";

    [Tooltip("씬에 개별 배치한 포인트 이름")]
    [SerializeField]
    private string waypointObjectName =
        "Boss Movement Point";

    [Header("웨이포인트 설정")]
    [Min(0.1f)]
    [SerializeField]
    private float waypointReachDistance = 0.8f;

    [Min(0.1f)]
    [SerializeField]
    private float navMeshSampleRadius = 2f;

    [Min(0f)]
    [SerializeField]
    private float maxWaypointHeightDifference = 3f;

    [Min(0f)]
    [SerializeField]
    private float spawnHeightTolerance = 1f;

    [Header("회전 설정")]
    [SerializeField]
    private float turnSpeed = 12f;

    [SerializeField]
    private float rotationOffset = -90f;

    [Header("디버그")]
    [SerializeField]
    private bool showDebugLog = true;

    private NavMeshAgent agent;
    private Enemy enemy;
    private MonsterMovement normalMovement;

    private int currentIndex;
    private bool initialized;
    private float retryAt;

    // =========================================
    // 초기화
    // =========================================

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemy = GetComponent<Enemy>();

        normalMovement =
            GetComponent<MonsterMovement>();

        if (normalMovement != null)
        {
            normalMovement.enabled = false;
        }

        agent.enabled = false;
        agent.updateRotation = false;
        agent.updatePosition = true;
        agent.updateUpAxis = true;
        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.15f;
    }

    private IEnumerator Start()
    {
        // Waypoints에서 스폰 경로를 설정하고
        // Enemy가 CSV 데이터를 불러올 시간을 확보
        yield return null;

        // 다른 이동 스크립트가 활성화되어 있으면 차단
        if (normalMovement != null)
        {
            normalMovement.enabled = false;
        }

        // 씬 웨이포인트 검색
        if (!FindDiamondPoints())
        {
            Debug.LogError(
                "[LOCKBIT] 보스 이동 포인트 검색 실패! " +
                "씬에 Boss Movement Point 5개가 있는지 확인하세요.",
                this
            );

            yield break;
        }

        // NavMesh 연결
        if (!InitializeNavMesh())
        {
            yield break;
        }

        initialized = true;
        currentIndex = 0;

        if (showDebugLog)
        {
            Debug.Log(
                $"[LOCKBIT] 보스 이동 초기화 완료! " +
                $"포인트 개수: {diamondPoints.Length}",
                this
            );
        }

        SetNextDestination();
    }

    // =========================================
    // 씬 웨이포인트 자동 검색
    // =========================================

    private bool FindDiamondPoints()
    {
        // 1. Inspector에 직접 연결한 값이 모두 유효한 경우
        if (ArePointsValid(diamondPoints))
        {
            return true;
        }

        // 2. 씬 부모 오브젝트로 검색
        GameObject routeParent =
            GameObject.Find(waypointParentName);

        if (routeParent != null)
        {
            List<Transform> points =
                new List<Transform>();

            foreach (Transform child
                     in routeParent.transform)
            {
                points.Add(child);
            }

            if (points.Count >= 4)
            {
                diamondPoints = points.ToArray();

                if (showDebugLog)
                {
                    Debug.Log(
                        "[LOCKBIT] 부모 오브젝트에서 " +
                        $"{diamondPoints.Length}개 포인트 검색 완료",
                        this
                    );
                }

                return true;
            }
        }

        // 3. 부모가 없는 씬 오브젝트 자동 검색
        // Boss Movement Point
        // Boss Movement Point (1)
        // Boss Movement Point (2)
        // ...

        List<Transform> foundPoints =
            new List<Transform>();

        // 첫 번째 포인트
        GameObject firstPoint =
            GameObject.Find(waypointObjectName);

        if (firstPoint != null)
        {
            foundPoints.Add(firstPoint.transform);
        }

        // 번호가 붙은 나머지 포인트
        for (int i = 1; i < 100; i++)
        {
            string pointName =
                $"{waypointObjectName} ({i})";

            GameObject point =
                GameObject.Find(pointName);

            if (point == null)
            {
                break;
            }

            foundPoints.Add(point.transform);
        }

        if (foundPoints.Count < 4)
        {
            return false;
        }

        diamondPoints = foundPoints.ToArray();

        if (showDebugLog)
        {
            for (int i = 0; i < diamondPoints.Length; i++)
            {
                Debug.Log(
                    $"[LOCKBIT] Point {i + 1}: " +
                    $"{diamondPoints[i].name} / " +
                    $"{diamondPoints[i].position}",
                    this
                );
            }
        }

        return true;
    }

    private bool ArePointsValid(Transform[] points)
    {
        if (points == null || points.Length < 4)
        {
            return false;
        }

        foreach (Transform point in points)
        {
            if (point == null)
            {
                return false;
            }
        }

        return true;
    }

    // =========================================
    // NavMesh 초기화
    // =========================================

    private bool InitializeNavMesh()
    {
        if (agent == null)
        {
            Debug.LogError(
                "[LOCKBIT] NavMeshAgent가 없습니다.",
                this
            );

            return false;
        }

        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

        Vector3 spawnPosition = transform.position;

        bool found = NavMesh.SamplePosition(
            spawnPosition,
            out NavMeshHit spawnHit,
            navMeshSampleRadius,
            filter
        );

        if (!found)
        {
            Debug.LogError(
                $"[LOCKBIT] 스폰 위치 NavMesh 검색 실패: " +
                $"{spawnPosition}",
                this
            );

            return false;
        }

        float heightDifference = Mathf.Abs(
            spawnPosition.y -
            spawnHit.position.y
        );

        if (heightDifference > spawnHeightTolerance)
        {
            Debug.LogError(
                "[LOCKBIT] 스폰 위치 높이 차이 초과!\n" +
                $"원본: {spawnPosition}\n" +
                $"NavMesh: {spawnHit.position}\n" +
                $"높이 차이: {heightDifference}",
                this
            );

            return false;
        }

        transform.position = spawnHit.position;

        agent.enabled = true;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "[LOCKBIT] NavMeshAgent 연결 실패",
                this
            );

            agent.enabled = false;
            return false;
        }

        agent.isStopped = false;
        agent.ResetPath();

        return true;
    }

    // =========================================
    // 이동 처리
    // =========================================

    private void Update()
    {
        if (!initialized)
            return;

        if (enemy == null || enemy.IsDeadCheck())
            return;

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        if (GameManager.instance != null &&
            GameManager.instance.isGameOver)
            return;

        // CSV 이동속도 및 치트 배속 유지
        agent.speed = Mathf.Max(
            0f,
            enemy.GetCurrentSpeed() *
            CheatManager.MonsterSpeedMultiplier
        );

        agent.acceleration = 50f;
        agent.angularSpeed = 360f;

        // 경로가 없으면 재설정
        if (!agent.hasPath &&
            !agent.pathPending &&
            Time.time >= retryAt)
        {
            SetNextDestination();
            return;
        }

        if (agent.pathPending)
            return;

        if (agent.pathStatus !=
            NavMeshPathStatus.PathComplete)
        {
            if (Time.time >= retryAt)
            {
                SetNextDestination();
            }

            return;
        }

        // 웨이포인트 도착 검사
        float reachDistance = Mathf.Max(
            waypointReachDistance,
            agent.stoppingDistance
        );

        if (!float.IsInfinity(agent.remainingDistance) &&
            !float.IsNaN(agent.remainingDistance) &&
            agent.remainingDistance <= reachDistance)
        {
            // 다음 포인트
            currentIndex =
                (currentIndex + 1) %
                diamondPoints.Length;

            SetNextDestination();
            return;
        }

        UpdateBossRotation();
    }

    // =========================================
    // 다음 웨이포인트 지정
    // =========================================

    private void SetNextDestination()
    {
        retryAt = Time.time + 1f;

        if (diamondPoints == null ||
            currentIndex >= diamondPoints.Length)
        {
            return;
        }

        Transform point = diamondPoints[currentIndex];

        if (point == null)
        {
            Debug.LogError(
                $"[LOCKBIT] Point {currentIndex + 1} 없음",
                this
            );

            return;
        }

        Vector3 requested = point.position;

        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

        bool found = NavMesh.SamplePosition(
            requested,
            out NavMeshHit hit,
            navMeshSampleRadius,
            filter
        );

        if (!found)
        {
            Debug.LogError(
                $"[LOCKBIT] Point {currentIndex + 1} " +
                "근처 NavMesh 없음",
                this
            );

            return;
        }

        float heightDifference = Mathf.Abs(
            hit.position.y -
            requested.y
        );

        if (heightDifference >
            maxWaypointHeightDifference)
        {
            Debug.LogError(
                $"[LOCKBIT] Point {currentIndex + 1} " +
                "높이 차이 초과",
                this
            );

            return;
        }

        NavMeshPath path = new NavMeshPath();

        bool calculated = agent.CalculatePath(
            hit.position,
            path
        );

        if (!calculated ||
            path.status !=
            NavMeshPathStatus.PathComplete)
        {
            Debug.LogError(
                $"[LOCKBIT] Point {currentIndex + 1} " +
                "경로 연결 실패",
                this
            );

            return;
        }

        agent.isStopped = false;

        if (!agent.SetDestination(hit.position))
        {
            Debug.LogError(
                $"[LOCKBIT] Point {currentIndex + 1} " +
                "목적지 설정 실패",
                this
            );

            return;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[LOCKBIT] 이동 중: " +
                $"{currentIndex + 1}/" +
                $"{diamondPoints.Length} " +
                $"→ {point.name}",
                this
            );
        }
    }

    // =========================================
    // 보스 회전
    // =========================================

    private void UpdateBossRotation()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction) *
            Quaternion.Euler(
                0f,
                rotationOffset,
                0f
            );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * turnSpeed
        );
    }
}
