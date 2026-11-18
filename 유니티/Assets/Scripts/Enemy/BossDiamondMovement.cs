using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// LOCKBIT(20052) 전용 이동기. MonsterMovement는 소환 검증을 위해 남기되 실행하지 않습니다.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(MonsterMovement))]
public class BossDiamondMovement : MonoBehaviour
{
    [Header("보스 이동 포인트")]
    [Tooltip("씬에 직접 배치된 포인트. 스폰 프리팹은 씬 오브젝트를 직렬화할 수 없으므로 부모 자동 검색을 권장합니다.")]
    [SerializeField] private Transform[] diamondPoints;

    [Tooltip("스테이지 3 씬에서 이 이름의 부모를 찾아 자식 순서대로 경로로 사용합니다.")]
    [SerializeField] private string waypointParentName = "BossDiamondWaypoints";

    [Tooltip("부모가 없을 때에만 사용되는 개별 포인트 이름")]
    [SerializeField] private string waypointObjectName = "Boss Movement Point";

    [Tooltip("부모 오브젝트가 있으면 Inspector 배열보다 해당 부모의 자식을 우선 사용합니다.")]
    [SerializeField] private bool preferSceneParentPoints = true;

    [Tooltip("자동 검색한 부모의 앞쪽 자식 몇 개를 사용할지 지정합니다. 2이면 두 지점만 왕복합니다.")]
    [SerializeField, Min(2)] private int autoPointCount = 2;

    [Header("소환 경로별 시작 포인트 (Stage 3은 B 고정)")]
    [Tooltip("Waypoints에서 A 경로(0)로 스폰했을 때 먼저 이동할 포인트 번호. 1 = Element 0")]
    [SerializeField, Min(1)] private int firstPointForPathA = 1;

    [Tooltip("Waypoints에서 B 경로(1)로 스폰했을 때 먼저 이동할 포인트 번호. 2 = Element 1")]
    [SerializeField, Min(1)] private int firstPointForPathB = 2;

    [Header("웨이포인트 설정")]
    [Tooltip("마지막 포인트 도착 시 방향을 반대로 바꿔 왕복합니다. 두 포인트는 1→2→1→2... 로 이동합니다.")]
    [SerializeField] private bool pingPongMovement = true;

    [Tooltip("포인트 간 전환 최소 간격. 서로 매우 가까운 포인트에서 매 프레임 반복하는 것을 방지합니다.")]
    [SerializeField, Min(0f)] private float minPointSwitchInterval = 0.15f;

    [SerializeField, Min(0.1f)] private float waypointReachDistance = 0.8f;
    [SerializeField, Min(0.1f)] private float navMeshSampleRadius = 2f;
    [SerializeField, Min(0f)] private float maxWaypointHeightDifference = 3f;
    [SerializeField, Min(0f)] private float spawnHeightTolerance = 1f;

    [Tooltip("포인트 X/Z와 NavMesh 표면 사이 최대 수평 오차")]
    [SerializeField, Min(0.05f)] private float maxWaypointHorizontalDifference = 2f;

    [Tooltip("포인트 Y가 실제 NavMesh 높이와 다를 때 위/아래 검색 간격")]
    [SerializeField, Min(0.1f)] private float waypointHeightProbeStep = 0.5f;

    [Header("재탐색")]
    [SerializeField, Min(0.1f)] private float destinationRetryInterval = 1f;
    [SerializeField, Min(1f)] private float stuckRetrySeconds = 4f;

    [Header("회전 설정")]
    [SerializeField] private float turnSpeed = 12f;
    [SerializeField] private float rotationOffset = -90f;

    [Header("목표 포인트 높이 보정")]
    [Tooltip("포인트 높이 주변에서 목표를 찾지 못하면 " + "현재 보스가 서 있는 NavMesh 높이를 기준으로 재탐색합니다.")]
    [SerializeField] private bool retryAtAgentHeight = true;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private bool usingCustomBRoute;
    private NavMeshAgent agent;
    private Enemy enemy;
    private MonsterMovement normalMovement;
    private int currentIndex;
    private int travelDirection = 1; // 1: 다음 번호, -1: 이전 번호
    private float lastPointSwitchTime = -999f;
    private bool initialized;
    private bool destinationAssigned;
    private Vector3 currentDestination;
    private float retryAt;
    private float lastWarningTime = -999f;
    private float lastProgressTime;
    private Vector3 lastProgressPosition;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemy = GetComponent<Enemy>();
        normalMovement = GetComponent<MonsterMovement>();
        // 일반 몬스터 이동과 보스 이동이 같은 NavMeshAgent를 동시에 제어하면 안 됩니다.
        if (normalMovement != null)
            normalMovement.enabled = false;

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
        // Waypoints.Instantiate와 Enemy.Start(CSV 읽기)가 끝나도록 한 프레임 대기.
        yield return null;

        if (normalMovement != null)
            normalMovement.enabled = false;

        int spawnPathIndex = normalMovement != null ? normalMovement.pathIndex : 0;

        // 실제 B 소환은 Waypoints가 담당합니다. 여기서는 같은 B 이동 경로를 사용합니다.
        string sceneKey = gameObject.scene.name.Replace(" ", "").Replace("_", "");
        if (string.Equals(sceneKey, "Stage3", System.StringComparison.OrdinalIgnoreCase))
        {
            spawnPathIndex = 1;
            if (normalMovement != null)
                normalMovement.pathIndex = spawnPathIndex;
        }

        if (!FindDiamondPoints(spawnPathIndex))
        {
            Debug.LogError("[LOCKBIT] 이동 포인트 검색 실패. 씬의 BossDiamondWaypoints에 자식 포인트를 두 개 이상 배치하세요.", this);
            yield break;
        }

        if (!InitializeNavMesh())
            yield break;

        // Waypoints.SpawnEnemy()가 Instantiate 직후 MonsterMovement.pathIndex를
        // 0(A) 또는 1(B)로 기록합니다. Start에서 한 프레임 기다렸으므로
        // 비활성화된 MonsterMovement에서도 경로 값을 안전하게 읽을 수 있습니다.
        int requestedPointNumber = spawnPathIndex == 1
            ? (usingCustomBRoute ? 1 : firstPointForPathB)
            : firstPointForPathA;

        // 포인트 번호는 Inspector에서 1부터, 배열 인덱스는 0부터 시작합니다.
        currentIndex = Mathf.Clamp(requestedPointNumber - 1, 0, diamondPoints.Length - 1);
        // A는 기본적으로 1번부터 증가, B는 마지막(2번)부터 감소합니다.
        // 3개 이상일 때 중간 포인트에서 시작하면 기본적으로 증가 방향으로 이동합니다.
        travelDirection = currentIndex >= diamondPoints.Length - 1 ? -1 : 1;
        lastPointSwitchTime = -999f;
        initialized = true;
        lastProgressPosition = agent.nextPosition;
        lastProgressTime = Time.time;

        if (requestedPointNumber > diamondPoints.Length)
        {
            Debug.LogWarning($"[LOCKBIT] {(spawnPathIndex == 1 ? "B" : "A")} 시작 포인트 " +
                $"{requestedPointNumber}번이 존재하지 않아 {currentIndex + 1}번으로 조정했습니다.", this);
        }

        Debug.Log($"[LOCKBIT] 소환 기준 이동 경로={(spawnPathIndex == 1 ? "B" : "A")} " +
                  $"(pathIndex={spawnPathIndex}), 첫 목표=Point {currentIndex + 1}/{diamondPoints.Length} " +
                  $"({diamondPoints[currentIndex].name}, {diamondPoints[currentIndex].position})", this);

        if (showDebugLog)
        {
            Debug.Log($"[LOCKBIT] 보스 경로 초기화: 사용 포인트 {diamondPoints.Length}개, " +
                      $"씬={gameObject.scene.name}, 시작={transform.position}", this);
            for (int i = 0; i < diamondPoints.Length; i++)
                Debug.Log($"[LOCKBIT] Point {i + 1}: {diamondPoints[i].name} / {diamondPoints[i].position}", diamondPoints[i]);
        }

        SetNextDestination();
    }

    // 반드시 현재 보스가 속한 씬에서 검색합니다. 다른 Stage에 동명이인이 있어도 잘못 잡지 않습니다.
    private Transform FindSceneTransform(string wantedName)
    {
        if (string.IsNullOrEmpty(wantedName) || !gameObject.scene.IsValid()) return null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, wantedName);
            if (found != null) return found;
        }
        return null;
    }

    private Transform FindRecursive(Transform parent, string wantedName)
    {
        if (parent.name == wantedName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindRecursive(parent.GetChild(i), wantedName);
            if (found != null) return found;
        }
        return null;
    }

    private bool FindDiamondPoints(int spawnPathIndex)
    {
        Transform routeParent = FindSceneTransform(waypointParentName);

        // BossDiamondRoute가 부모에 붙어 있으면 Inspector에서 직접 지정한
        // Element 0, Element 1 순서를 사용합니다. 부모 자식 순서와 독립적입니다.
        if (routeParent != null)
        {
            BossDiamondRoute configuredRoute = routeParent.GetComponent<BossDiamondRoute>();
            if (configuredRoute != null)
            {
                if (!configuredRoute.TryGetRoute(spawnPathIndex, out Transform[] configuredPoints, out string error))
                {
                    Debug.LogError($"[LOCKBIT] BossDiamondRoute 설정 오류: {error}", configuredRoute);
                    return false;
                }
                diamondPoints = configuredPoints;
                usingCustomBRoute = spawnPathIndex == 1 && configuredRoute.HasCustomBRoute;
                if (showDebugLog)
                    Debug.Log($"[LOCKBIT] BossDiamondRoute에서 {diamondPoints.Length}개 포인트를 읽었습니다.", configuredRoute);
                return true;
            }
        }

        // 스폰 프리팹의 이전 Inspector 배열에 오래된 포인트 5개가 남아 있어도
        // 씬에 배치된 BossDiamondWaypoints 자식의 앞쪽 2개를 우선 사용합니다.
        if (preferSceneParentPoints && routeParent != null)
            return TryUseParentChildren(routeParent);
        if (ArePointsValid(diamondPoints)) return true;
        if (!preferSceneParentPoints && TryUseParentChildren(routeParent)) return true;

        // 부모가 아예 없던 예전 씬을 위한 호환 경로.
        // 반드시 현재 씬에서만 찾고, 지정한 개수까지만 사용합니다.
        List<Transform> namedPoints = new List<Transform>();
        for (int i = 0; i < Mathf.Max(2, autoPointCount); i++)
        {
            string pointName = i == 0 ? waypointObjectName : $"{waypointObjectName} ({i})";
            Transform point = FindSceneTransform(pointName);
            if (point == null) break;
            namedPoints.Add(point);
        }
        if (namedPoints.Count >= 2)
        {
            diamondPoints = namedPoints.ToArray();
            return true;
        }
        return false;
    }

    private bool TryUseParentChildren(Transform routeParent)
    {
        if (routeParent == null) return false;
        if (routeParent.childCount < 2)
        {
            Debug.LogError($"[LOCKBIT] '{routeParent.name}'의 자식 포인트가 {routeParent.childCount}개입니다. 최소 2개가 필요합니다.", routeParent);
            return false;
        }

        int count = Mathf.Min(routeParent.childCount, Mathf.Max(2, autoPointCount));
        Transform[] route = new Transform[count];
        for (int i = 0; i < count; i++)
            route[i] = routeParent.GetChild(i);

        diamondPoints = route;
        if (showDebugLog && routeParent.childCount > count)
            Debug.LogWarning($"[LOCKBIT] '{routeParent.name}'의 자식 {routeParent.childCount}개 중 앞쪽 {count}개만 사용합니다. " +
                             "다른 포인트도 사용하려면 Auto Point Count를 늘리세요.", routeParent);
        return true;
    }

    private bool ArePointsValid(Transform[] points)
    {
        if (points == null || points.Length < 2) return false;
        foreach (Transform point in points)
        {
            if (point == null || point.gameObject.scene != gameObject.scene)
                return false;
        }
        return true;
    }

    private NavMeshQueryFilter GetFilter()
    {
        return new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
    }

    private bool InitializeNavMesh()
    {
        if (agent == null) return false;

        // 다른 이동 스크립트의 Awake() 실행 순서 때문에 변경되었을 수 있으므로 재설정.
        agent.updatePosition = true;
        agent.updateRotation = false;

        Vector3 requested = transform.position;
        if (!NavMesh.SamplePosition(requested, out NavMeshHit hit,
                Mathf.Max(0.1f, navMeshSampleRadius), GetFilter()))
        {
            Debug.LogError($"[LOCKBIT] 소환 NavMesh 없음: {requested}, AgentType={agent.agentTypeID}", this);
            return false;
        }

        float height = Mathf.Abs(requested.y - hit.position.y);
        if (height > spawnHeightTolerance)
        {
            Debug.LogError($"[LOCKBIT] 소환 높이 차이 초과: 요청={requested}, NavMesh={hit.position}, " +
                           $"차이={height:F2}, 허용={spawnHeightTolerance:F2}", this);
            return false;
        }

        transform.position = hit.position;
        agent.enabled = true;
        if (!agent.isOnNavMesh)
        {
            Debug.LogError($"[LOCKBIT] NavMeshAgent 바인딩 실패: {hit.position}", this);
            agent.enabled = false;
            return false;
        }

        agent.isStopped = false;
        agent.ResetPath();
        return true;
    }

    private void Update()
    {
        if (!initialized || enemy == null || enemy.IsDeadCheck()) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

        agent.speed = Mathf.Max(0f, enemy.GetCurrentSpeed() * CheatManager.MonsterSpeedMultiplier);
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;

        // 먼저 실제 도착 여부를 판단합니다. NavMeshAgent가 포인트 도착 후
        // hasPath=false / remainingDistance=Infinity를 반환해도 왕복이 멈추지 않게 합니다.
        if (destinationAssigned && ReachedDestination())
        {
            if (Time.time - lastPointSwitchTime >= minPointSwitchInterval)
            {
                AdvanceToNextPoint();
                SetNextDestination();
            }
            return;
        }

        // 새 목표 경로 계산 중에는 이전 경로 상태로 실패 처리하지 않습니다.
        if (agent.pathPending) return;

        if (!destinationAssigned || !agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            if (Time.time >= retryAt)
                SetNextDestination();
            return;
        }

        if (agent.speed > 0.1f && !agent.isStopped)
        {
            Vector3 currentPosition = agent.nextPosition;
            if (HorizontalDistance(currentPosition, lastProgressPosition) >= 0.15f)
            {
                lastProgressPosition = currentPosition;
                lastProgressTime = Time.time;
            }
            else if (Time.time - lastProgressTime >= Mathf.Max(1f, stuckRetrySeconds))
            {
                LogPointFailure("이동 정지 - 현재 목적지를 재탐색합니다", currentIndex);
                destinationAssigned = false;
                agent.ResetPath();
                retryAt = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
                lastProgressTime = Time.time;
                return;
            }
        }
        else
        {
            lastProgressPosition = agent.nextPosition;
            lastProgressTime = Time.time;
        }

        UpdateBossRotation();
    }

    // 2개: 1→2→1→2→...
    // 3개 이상: 1→2→3→2→1→... (마지막에서 첫 번째로 순간적으로 건너뛰지 않음)
    private void AdvanceToNextPoint()
    {
        if (diamondPoints == null || diamondPoints.Length < 2) return;

        int previous = currentIndex;
        if (pingPongMovement)
        {
            if (currentIndex >= diamondPoints.Length - 1)
                travelDirection = -1;
            else if (currentIndex <= 0)
                travelDirection = 1;

            currentIndex = Mathf.Clamp(currentIndex + travelDirection, 0, diamondPoints.Length - 1);
        }
        else
        {
            // 기존 원형 순환을 원하는 경우 Inspector에서 Ping Pong Movement 해제
            currentIndex = (currentIndex + 1) % diamondPoints.Length;
        }

        lastPointSwitchTime = Time.time;
        destinationAssigned = false;

        if (showDebugLog)
            Debug.Log($"[LOCKBIT] Point {previous + 1} 도착 → Point {currentIndex + 1} 이동 " +
                      $"({(travelDirection > 0 ? "정방향" : "역방향")})", this);
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private bool ReachedDestination()
    {
        float reach = Mathf.Max(0.1f, waypointReachDistance, agent.stoppingDistance);
        float horizontal = HorizontalDistance(agent.nextPosition, currentDestination);
        float vertical = Mathf.Abs(agent.nextPosition.y - currentDestination.y);
        float verticalReach = Mathf.Max(1f, agent.height);

        // 실제 위치로 도착을 판정: 목적지에 도착해 NavMesh 경로가 사라져도 성공
        if (horizontal <= reach && vertical <= verticalReach)
            return true;

        // NavMeshAgent 자동 제동 중 잔여거리 기반으로 도착을 보조 판정
        float remaining = agent.remainingDistance;
        return !float.IsNaN(remaining) && !float.IsInfinity(remaining) &&
               remaining <= reach &&
               horizontal <= Mathf.Max(reach + 0.25f, agent.stoppingDistance + 0.35f) &&
               vertical <= verticalReach;
    }

    private bool TryFindPointNavMesh(
    Vector3 requested,
    out Vector3 result,
    out string reason)
    {
        result = requested;

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
        {
            reason = "현재 보스가 NavMesh에 연결되어 있지 않습니다.";
            return false;
        }

        // 1차: 기존 포인트 높이 기준 탐색
        if (TryFindPointAtHeight(
            requested,
            requested.y,
            out result,
            out string originalReason))
        {
            reason = "성공";
            return true;
        }

        // 2차: 현재 보스가 서 있는 높이 기준 탐색
        if (retryAtAgentHeight &&
            Mathf.Abs(requested.y - agent.nextPosition.y) > 0.05f)
        {
            if (TryFindPointAtHeight(
                requested,
                agent.nextPosition.y,
                out result,
                out string fallbackReason))
            {
                reason = "현재 보스 높이를 기준으로 목표 보정 성공";

                if (showDebugLog)
                {
                    Debug.LogWarning(
                        $"[LOCKBIT] 목표 높이 보정: " +
                        $"요청={requested}, 보정={result}\n" +
                        "씬의 보스 이동 포인트 Y 좌표를 확인하세요.",
                        this
                    );
                }

                return true;
            }

            reason =
                $"포인트 높이 탐색 실패: {originalReason}\n" +
                $"보스 높이 탐색 실패: {fallbackReason}";

            return false;
        }

        reason = originalReason;
        return false;
    }

    private bool TryFindPointAtHeight(
        Vector3 requested,
        float referenceHeight,
        out Vector3 result,
        out string reason)
    {
        result = requested;

        NavMeshQueryFilter filter = GetFilter();

        float heightLimit =
            Mathf.Max(0f, maxWaypointHeightDifference);

        float step =
            Mathf.Max(0.1f, waypointHeightProbeStep);

        int count = Mathf.CeilToInt(heightLimit / step);

        float searchRadius =
            Mathf.Max(0.1f, navMeshSampleRadius);

        float horizontalLimit =
            Mathf.Max(0.05f, maxWaypointHorizontalDifference);

        bool sawSurface = false;
        bool withinLimits = false;
        float bestScore = float.PositiveInfinity;

        NavMeshPath path = new NavMeshPath();

        for (int i = -count; i <= count; i++)
        {
            Vector3 probe = new Vector3(
                requested.x,
                referenceHeight + i * step,
                requested.z
            );

            if (!NavMesh.SamplePosition(
                probe,
                out NavMeshHit hit,
                searchRadius,
                filter))
            {
                continue;
            }

            sawSurface = true;

            float horizontal =
                HorizontalDistance(requested, hit.position);

            float height =
                Mathf.Abs(referenceHeight - hit.position.y);

            if (horizontal > horizontalLimit ||
                height > heightLimit)
            {
                continue;
            }

            withinLimits = true;

            if (!agent.CalculatePath(hit.position, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            float score = horizontal * 4f + height;

            if (score >= bestScore)
                continue;

            bestScore = score;
            result = hit.position;
        }

        if (!float.IsPositiveInfinity(bestScore))
        {
            reason = "성공";
            return true;
        }

        if (!sawSurface)
        {
            reason =
                $"사용 가능한 NavMesh 표면 없음. " +
                $"검색 높이={referenceHeight:F2}, " +
                $"AgentType={agent.agentTypeID}, " +
                $"AreaMask={agent.areaMask}, " +
                $"반경={searchRadius:F2}";
        }
        else if (!withinLimits)
        {
            reason =
                "NavMesh는 있으나 수평/높이 허용 범위 밖입니다.";
        }
        else
        {
            reason =
                "목표 표면은 있으나 현재 보스 위치에서 " +
                "완전한 경로가 연결되지 않습니다.";
        }

        return false;
    }

    private void SetNextDestination()
    {
        retryAt = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
        destinationAssigned = false;

        if (diamondPoints == null || currentIndex < 0 || currentIndex >= diamondPoints.Length ||
            agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        Transform point = diamondPoints[currentIndex];
        if (point == null)
        {
            LogPointFailure("포인트 오브젝트 참조가 비어 있습니다", currentIndex);
            return;
        }

        if (!TryFindPointNavMesh(point.position, out Vector3 destination, out string reason))
        {
            LogPointFailure(reason, currentIndex);
            return;
        }

        agent.isStopped = false;
        if (!agent.SetDestination(destination))
        {
            LogPointFailure($"SetDestination 실패: 목적지={destination}", currentIndex);
            return;
        }

        currentDestination = destination;
        destinationAssigned = true;
        lastProgressPosition = agent.nextPosition;
        lastProgressTime = Time.time;

        if (showDebugLog)
            Debug.Log($"[LOCKBIT] 포인트 {currentIndex + 1}/{diamondPoints.Length} 이동 시작: " +
                      $"{point.name} 요청={point.position}, NavMesh={destination}", point);
    }

    private void LogPointFailure(string reason, int index)
    {
        // 매 프레임 경고를 출력하지 않도록 제한합니다.
        if (Time.time - lastWarningTime < 3f) return;
        lastWarningTime = Time.time;
        Transform point = diamondPoints != null && index >= 0 && index < diamondPoints.Length
            ? diamondPoints[index] : null;
        string pointName = point != null ? point.name : "없음";
        string pointPosition = point != null ? point.position.ToString() : "없음";
        Debug.LogError($"[LOCKBIT] Point {index + 1}/{(diamondPoints != null ? diamondPoints.Length : 0)} 이동 실패: " +
                       $"{reason}\n오브젝트={pointName}, 좌표={pointPosition}\n" +
                       $"AgentType={agent.agentTypeID}, 현재 위치={agent.nextPosition}", point != null ? (Object)point : this);
    }

    private void UpdateBossRotation()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, rotationOffset, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
    }

    private void OnDrawGizmosSelected()
    {
        if (diamondPoints == null || diamondPoints.Length == 0) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < diamondPoints.Length; i++)
        {
            Transform point = diamondPoints[i];
            if (point == null) continue;
            Gizmos.DrawWireSphere(point.position, Mathf.Max(0.2f, waypointReachDistance));
            // 왕복이면 인접 포인트끼리 연결하고, 마지막→첫 번째 직선은 그리지 않음.
            if (pingPongMovement)
            {
                if (i + 1 < diamondPoints.Length && diamondPoints[i + 1] != null)
                    Gizmos.DrawLine(point.position, diamondPoints[i + 1].position);
            }
            else
            {
                Transform next = diamondPoints[(i + 1) % diamondPoints.Length];
                if (next != null) Gizmos.DrawLine(point.position, next.position);
            }
        }
    }
}
