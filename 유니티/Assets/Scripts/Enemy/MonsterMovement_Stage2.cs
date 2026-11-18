using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement_Stage2 : MonoBehaviour
{
    [Header("스테이지 2 경로 (0=A, 1=B)")]
    public int pathIndex = 0;

    [Header("이동 설정")]
    [Min(0.1f)] public float waypointReachDistance = 0.5f;
    [Min(0.05f)] public float navMeshSearchRadius = 1f;
    [Min(0f)] public float maxHeightDifference = 0.75f;
    [Tooltip("Waypoint와 NavMesh의 수평 위치 차이 허용치")]
    [Min(0.05f)] public float waypointHorizontalTolerance = 3f;
    [Tooltip("Waypoint가 NavMesh 표면보다 위/아래에 배치된 경우 탐색할 높이 범위")]
    [Min(0f)] public float waypointVerticalTolerance = 5f;
    [Tooltip("스폰이 첫 웨이포인트 근처면 첫 웨이포인트를 통과한 것으로 처리")]
    [Min(0f)] public float firstWaypointSkipDistance = 0.75f;
    [Min(0.1f)] public float waypointHeightProbeStep = 0.5f;

    [Header("목적지 재탐색")]
    [Min(0.1f)] public float destinationRetryInterval = 1f;

    [Header("스테이지 2 웜(20012) 물리 보정")]
    [Tooltip("Worm_2의 Rigidbody를 IsKinematic=True, Gravity=False, 위치 고정 해제로 자동 보정")]
    public bool autoFixWormRigidbody = true;
    [Tooltip("Worm_2 자식 Animator의 Apply Root Motion을 끔")]
    public bool disableWormRootMotion = true;
    [Tooltip("Worm_2의 NavMesh 시뮬레이션 좌표를 루트 Transform에 직접 반영")]
    public bool manualWormPositionSync = true;

    [Header("이동 정지 감지/진단")]
    [Min(1f)] public float stuckRetrySeconds = 3f;
    public bool diagnoseStationaryWorm = true;
    [Min(1f)] public float wormDiagnosticInterval = 3f;

    [Header("회전")]
    public float rotationSpeed = 12f;
    public float rotationOffset = -90f;

    [Header("Trojan 전용 바라보는 방향 (20031~20033)")]
    [Tooltip("Trojan 루트의 Y축 방향 보정. Enemy의 Body001 모델 보정과 별개입니다. 실행 중 이 값을 조절할 수 있습니다.")]
    public float trojanYawOffset = 0f;
    private bool IsTrojan => enemyStats != null && enemyStats.enemyID >= 20031 && enemyStats.enemyID <= 20033;

    [Header("Spyware 전용 바라보는 방향 (20041~20043)")]
    [Tooltip("Spyware 루트의 Y축 보정. 기존 모델 회전, 공중 부유 높이와는 별개입니다. 실행 중 조절 가능합니다.")]
    public float spywareYawOffset = 0f;
    private bool IsSpyware => enemyStats != null && enemyStats.enemyID >= 20041 && enemyStats.enemyID <= 20043;

    [Header("중앙 타워 공격")]
    [Min(0f)] public float attackDuration = 1.5f;

    [Header("기지 조기 공격 방지")]
    [Tooltip("Goal 트리거가 몸통에 먼저 닿아도 마지막 웨이포인트 근처에 오기 전에는 공격하지 않습니다.")]
    public bool requireFinalWaypointForAttack = true;
    [Tooltip("마지막 웨이포인트의 실제 NavMesh 목적지까지 허용하는 수평 거리(미터)")]
    [Min(0.1f)] public float goalArrivalHorizontalTolerance = 1.25f;
    [Tooltip("마지막 웨이포인트의 실제 NavMesh 목적지까지 허용하는 수직 거리(미터)")]
    [Min(0.1f)] public float goalArrivalVerticalTolerance = 2f;
    [Tooltip("Goal 트리거를 일찍 밟았을 때 이유를 3초 간격으로 출력합니다.")]
    public bool logEarlyGoalTriggers = true;

    [Header("디버그")]
    public bool showDebugLog = true;

    private NavMeshAgent agent;
    private Enemy enemyStats;
    private EnemyAnimation enemyAnimation;
    private Transform[] currentPath;
    private int currentIndex;
    private bool initializationFailed;
    private bool hasFinished;
    private bool isAttacking;
    private bool isDashing;
    private bool destinationAssigned;
    private float dashMultiplier = 1f;
    private float spawnTime;
    private float nextDestinationRetryTime;
    private float lastDestinationWarningTime = -999f;
    private float lastProgressTime;
    private Vector3 lastProgressPosition;
    private float nextWormDiagnosticTime;
    private Vector3 lastWormDiagnosticRootPosition;
    private Vector3 lastWormDiagnosticAgentPosition;
    private string lastDestinationFailure = "";
    private float nextWormPhysicsCheckTime;
    private Vector3 finalWaypointNavPosition;
    private bool hasFinalWaypointNavPosition;

    // NavMeshAgent.remainingDistance가 경로 재계산/ResetPath 직후 0으로 표시되어도
    // 현재 웨이포인트에 실제 도착했는지 검증하기 위한 NavMesh 목적지.
    private Vector3 activeWaypointNavPosition;
    private bool hasActiveWaypointNavPosition;
    private float lastEarlyGoalWarningTime = -999f;

    // 20051 MALLOX는 Stage 2/3 공용 MonsterMovement를 사용하고,
    // Worm_2(20012) 등 스테이지 2 일반 몬스터만 이 스크립트를 사용합니다.
    private bool IsWorm2 => enemyStats != null && enemyStats.enemyID == 20012;

    // Waypoints_Stage2의 탐색 허용치와 이동 목적지 탐색 허용치를 일치시킨다.
    // 소환된 인스턴스에만 적용되며 프리팹 에셋은 변경하지 않는다.
    public void ConfigureWaypointSearch(float horizontalTolerance, float verticalTolerance, float probeStep)
    {
        // 스폰 허용치를 이동 허용치에 그대로 덮어쓰지 않는다.
        // Inspector에 설정된 더 넓은 목적지 탐색 범위를 보존한다.
        waypointHorizontalTolerance = Mathf.Max(waypointHorizontalTolerance, Mathf.Max(0.05f, horizontalTolerance));
        waypointVerticalTolerance = Mathf.Max(waypointVerticalTolerance, Mathf.Max(0f, verticalTolerance));
        waypointHeightProbeStep = Mathf.Min(Mathf.Max(0.1f, waypointHeightProbeStep), Mathf.Max(0.1f, probeStep));
        if (showDebugLog)
            Debug.Log($"[Stage2 Move] 목적지 탐색범위 유지: XZ={waypointHorizontalTolerance:F2}m, Y={waypointVerticalTolerance:F2}m, Step={waypointHeightProbeStep:F2}m", this);
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        enemyAnimation = GetComponent<EnemyAnimation>();

        // 20051은 Stage 2와 3 모두 공용 이동 스크립트만 사용해야 합니다.
        if ((enemyStats != null && enemyStats.enemyID == 20051) || GetComponent<MidBossMallox>() != null)
        {
            initializationFailed = true;
            // MALLOX는 공용 MonsterMovement가 담당합니다.
            // 비활성화된 이 컴포넌트는 NavMeshAgent 설정을 변경하지 않습니다.
            if (showDebugLog)
                Debug.Log("[Stage2 Move] MALLOX 이동을 공용 MonsterMovement에 맡깁니다.", this);
            enabled = false;
            return;
        }

        if (GetComponent<MonsterMovement>() != null)
        {
            initializationFailed = true;
            Debug.LogError($"[Stage2 Move] {name}: MonsterMovement와 중복 부착. 프리팹에서 일반 이동 스크립트를 제거하세요.", this);
            enabled = false;
            return;
        }

        // Stage 2 Worm_2만 물리/애니메이션 이동 충돌을 보정합니다.
        ConfigureWorm2Physics();
        ConfigureWorm2Animators();

        agent.enabled = false;
        agent.updateRotation = false;
        agent.updateUpAxis = true;
        agent.updatePosition = !(IsWorm2 && manualWormPositionSync);
        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.1f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    // 물리 Rigidbody와 NavMeshAgent가 동일한 루트 위치를 동시에 제어하지 않도록 설정.
    private void ConfigureWorm2Physics()
    {
        if (!IsWorm2 || !autoFixWormRigidbody) return;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) return;

        RigidbodyConstraints freezePosition = RigidbodyConstraints.FreezePositionX |
                                              RigidbodyConstraints.FreezePositionY |
                                              RigidbodyConstraints.FreezePositionZ;
        bool needsFix = !body.isKinematic || body.useGravity ||
                        (body.constraints & freezePosition) != 0;

        if (!needsFix) return;

        // FreezeRotation은 유지하며 FreezeAll 안의 위치 고정만 해제.
        body.isKinematic = true;
        body.useGravity = false;
        body.constraints &= ~freezePosition;

        if (showDebugLog)
            Debug.Log($"[Stage2 Worm] Rigidbody 보정: {name}, " +
                $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, " +
                $"Constraints={body.constraints}", this);
    }

    private void ConfigureWorm2Animators()
    {
        if (!IsWorm2 || !disableWormRootMotion) return;

        foreach (Animator animator in GetComponentsInChildren<Animator>(true))
        {
            if (animator != null && animator.applyRootMotion)
                animator.applyRootMotion = false;
        }
    }

    private void Start()
    {
        if (initializationFailed) return;
        ConfigureWorm2Physics();
        ConfigureWorm2Animators();
        spawnTime = Time.time;
        StartCoroutine(InitializeMovement());
    }

    private IEnumerator InitializeMovement()
    {
        // Instantiate 직후 Waypoints_Stage2가 pathIndex를 전달할 때까지 기다린다.
        yield return null;
        if (initializationFailed || !isActiveAndEnabled) yield break;

        if (pathIndex != 0 && pathIndex != 1)
        {
            Debug.LogError($"[Stage2 Move] 잘못된 pathIndex={pathIndex}, 몬스터={name}", this);
            yield break;
        }

        currentPath = pathIndex == 0 ? Waypoints_Stage2.path1Points : Waypoints_Stage2.path2Points;
        if (currentPath == null || currentPath.Length < 2 || currentPath[0] == null)
        {
            Debug.LogError($"[Stage2 Move] 이동 경로 부족: {name}, 경로={pathIndex}", this);
            yield break;
        }

        // 이전 경로/목표 지점을 재사용하지 않도록 초기화
        hasFinalWaypointNavPosition = false;
        Vector3 requestedSpawn = transform.position;
        if (!TrySampleSpawn(requestedSpawn, out Vector3 validSpawn))
        {
            Debug.LogError($"[Stage2 Move] 스폰 NavMesh 실패: {name}, 위치={requestedSpawn}, AgentType={agent.agentTypeID}", this);
            yield break;
        }

        // 소환 지점은 Waypoints_Stage2가 찾은 NavMesh 상의 좌표입니다.
        ConfigureWorm2Physics();
        transform.position = validSpawn;
        agent.updatePosition = !(IsWorm2 && manualWormPositionSync);
        agent.enabled = true;
        yield return null;
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            Debug.LogError($"[Stage2 Move] NavMeshAgent 연결 실패: {name}, 위치={validSpawn}", this);
            agent.enabled = false;
            yield break;
        }

        agent.isStopped = false;
        agent.ResetPath();
        ApplyMonsterSpeed();

        // 첫 번째 웨이포인트가 소환점과 겹치면 경로 탐색 성공 여부와 관계없이 통과.
        // 원본 Y가 NavMesh보다 높아도 수평 좌표가 가깝다면 이미 진입한 것으로 처리.
        currentIndex = 0;
        if (currentPath[0] != null &&
            HorizontalDistance(validSpawn, currentPath[0].position) <= firstWaypointSkipDistance &&
            Mathf.Abs(validSpawn.y - currentPath[0].position.y) <=
                Mathf.Max(waypointVerticalTolerance, maxHeightDifference))
        {
            currentIndex = 1;
        }

        lastProgressPosition = agent.nextPosition;
        lastProgressTime = Time.time;
        lastWormDiagnosticRootPosition = transform.position;
        lastWormDiagnosticAgentPosition = agent.nextPosition;
        nextWormDiagnosticTime = Time.time + Mathf.Max(1f, wormDiagnosticInterval);

        if (showDebugLog)
            Debug.Log($"[Stage2 Move] 초기화: {name}, 경로={(pathIndex == 0 ? "A" : "B")}, " +
                      $"스폰={validSpawn}, 다음 Waypoint[{currentIndex}], CSV속도={agent.speed}, " +
                      $"AgentOnNavMesh={agent.isOnNavMesh}, UpdatePosition={agent.updatePosition}", this);

        SetNextDestination();
    }

    private NavMeshQueryFilter BuildFilter()
    {
        return new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
    }

    private bool TrySampleSpawn(Vector3 requested, out Vector3 result)
    {
        result = requested;
        if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, navMeshSearchRadius, BuildFilter()))
            return false;
        if (Mathf.Abs(requested.y - hit.position.y) > maxHeightDifference)
            return false;
        result = hit.position;
        return true;
    }

    private float HorizontalDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    // 웨이포인트 오브젝트가 공중에 떠 있어도 수평으로 가까운 NavMesh 표면을 검색한다.
    // 연결되지 않은 NavMesh 섬은 CalculatePath로 배제한다.
    private bool TryFindWaypointDestination(Vector3 requested, out Vector3 result)
    {
        result = requested;
        NavMeshQueryFilter filter = BuildFilter();
        NavMeshPath path = new NavMeshPath();
        float bestDistance = float.PositiveInfinity;
        bool found = false;
        float yStep = Mathf.Max(0.1f, waypointHeightProbeStep);
        int steps = Mathf.CeilToInt(waypointVerticalTolerance / yStep);

        // 원래 Y, 현재 NavMesh 높이, 그리고 위아래 후보를 확인한다.
        for (int i = -steps; i <= steps; i++)
        {
            float offset = i * yStep;
            Vector3 probe = new Vector3(requested.x, requested.y + offset, requested.z);
            TryCandidate(probe, requested, filter, path, ref found, ref bestDistance, ref result);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            Vector3 probeAtAgentHeight = new Vector3(requested.x, agent.nextPosition.y, requested.z);
            TryCandidate(probeAtAgentHeight, requested, filter, path, ref found, ref bestDistance, ref result);
        }

        return found;
    }

    private void TryCandidate(
        Vector3 probe,
        Vector3 requested,
        NavMeshQueryFilter filter,
        NavMeshPath path,
        ref bool found,
        ref float bestDistance,
        ref Vector3 bestResult)
    {
        if (!NavMesh.SamplePosition(probe, out NavMeshHit hit,
                Mathf.Max(navMeshSearchRadius, waypointHorizontalTolerance), filter))
            return;

        if (HorizontalDistance(requested, hit.position) > waypointHorizontalTolerance)
            return;
        if (Mathf.Abs(requested.y - hit.position.y) > waypointVerticalTolerance)
            return;

        if (agent.enabled && agent.isOnNavMesh)
        {
            if (!agent.CalculatePath(hit.position, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                return;
        }

        // 다층 NavMesh에서는 포인트와 가까운 높이를 우선한다.
        // 기존 Y 가중치 0.05는 통로 아래쪽 NavMesh를 고르는 원인이 될 수 있다.
        float score = HorizontalDistance(requested, hit.position) * 2f +
                      Mathf.Abs(requested.y - hit.position.y) * 3f;
        if (score >= bestDistance) return;

        bestDistance = score;
        bestResult = hit.position;
        found = true;
    }

    private void SetNextDestination()
    {
        destinationAssigned = false;
        hasActiveWaypointNavPosition = false;
        nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
        if (currentPath == null || currentIndex >= currentPath.Length) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        Transform waypoint = currentPath[currentIndex];
        if (waypoint == null)
        {
            Debug.LogError($"[Stage2 Move] {name}: Waypoint[{currentIndex}]가 비어 있습니다.", this);
            return;
        }

        if (!TryFindWaypointDestination(waypoint.position, out Vector3 destination))
        {
            lastDestinationFailure = $"Waypoint[{currentIndex}] 목적지 탐색 실패: {waypoint.position}";
            // 영구 정지 대신 주기적으로 재검사. 잘못 Bake된 경로는 자동으로 고쳐지지 않는다.
            nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
            if (Time.time - lastDestinationWarningTime >= 5f)
            {
                lastDestinationWarningTime = Time.time;
                Debug.LogError($"[Stage2 Move] {name}: Waypoint[{currentIndex}] 목적지 탐색 실패 (NavMesh 또는 좌표 문제). " +
                    $"원본={waypoint.position}, Agent위치={agent.nextPosition}, " +
                    $"수평허용={waypointHorizontalTolerance}, 높이허용={waypointVerticalTolerance}, " +
                    $"AgentType={agent.agentTypeID}. 경로 연결 및 NavMesh 높이를 확인하세요.", this);
            }
            return;
        }

        // SetDestination 성공 여부와 무관하게, 탐색된 '실제 목적지'를 기억해
        // remainingDistance=0 / hasPath=false만으로 다음 포인트로 건너뛰지 않게 합니다.
        activeWaypointNavPosition = destination;
        hasActiveWaypointNavPosition = true;

        // 마지막 경유지의 원본 Transform 높이가 도로와 달라도
        // 실제 NavMesh 위에 투영한 좌표를 최종 도착 판정에 사용합니다.
        if (currentIndex == currentPath.Length - 1)
        {
            finalWaypointNavPosition = destination;
            hasFinalWaypointNavPosition = true;
        }

        // 현재 에이전트가 목적지에 있으면 다음 점으로 바로 넘어갑니다.
        // 단, 이미 모든 지점을 통과했으면 기존 Goal 공격 루틴을 사용합니다.
        if (ReachedActiveWaypoint())
        {
            currentIndex++;
            if (currentIndex < currentPath.Length) SetNextDestination();
            else OnReachGoal();
            return;
        }

        agent.isStopped = false;
        destinationAssigned = agent.SetDestination(destination);
        if (!destinationAssigned)
        {
            lastDestinationFailure = $"SetDestination 실패: {destination}";
            if (Time.time - lastDestinationWarningTime >= 5f)
            {
                lastDestinationWarningTime = Time.time;
                Debug.LogError($"[Stage2 Move] {name}: SetDestination 실패, 목적지={destination}", this);
            }
        }
        else
        {
            lastDestinationFailure = "";
            lastProgressPosition = agent.nextPosition;
            lastProgressTime = Time.time;
            if (showDebugLog)
                Debug.Log($"[Stage2 Move] {name}: Waypoint[{currentIndex}] " +
                          $"원본={waypoint.position} → NavMesh={destination}", this);
        }
    }

    private void Update()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        ApplyMonsterSpeed();
        DiagnoseWorm2Movement();

        // 다른 컴포넌트가 런타임에 웜 Rigidbody 설정을 되돌리는 경우 재보정합니다.
        if (IsWorm2 && Time.time >= nextWormPhysicsCheckTime)
        {
            nextWormPhysicsCheckTime = Time.time + 1f;
            ConfigureWorm2Physics();
            ConfigureWorm2Animators();
        }

        // 마지막 지점을 통과했지만 소환 직후 1초 제한으로 공격이 지연된 경우도 처리.
        if (currentPath != null && currentIndex >= currentPath.Length)
        {
            // 기존 코드에서는 마지막 포인트에서 5m 이상 떨어져도
            // remainingDistance=0으로 착각하면 경로가 끝난 채 계속 정지했습니다.
            // 실제 위치가 마지막 NavMesh 목표에 닿지 않았다면 재탐색합니다.
            if (hasFinalWaypointNavPosition &&
                !ReachedFinalWaypointPosition())
            {
                currentIndex = currentPath.Length - 1;
                destinationAssigned = false;
                if (Time.time >= nextDestinationRetryTime)
                    SetNextDestination();
                return;
            }

            OnReachGoal();
            return;
        }

        if (!destinationAssigned)
        {
            if (Time.time >= nextDestinationRetryTime)
                SetNextDestination();
            return;
        }
        if (agent.pathPending) return;

        // 웜의 속도는 정상인데 NavMesh 좌표가 3초 이상 움직이지 않으면 재탐색.
        // 스턴/이동속도 0 상태에서는 재탐색을 하지 않습니다.
        if (agent.speed > 0.1f && !agent.isStopped)
        {
            if (HorizontalDistance(lastProgressPosition, agent.nextPosition) > 0.15f)
            {
                lastProgressPosition = agent.nextPosition;
                lastProgressTime = Time.time;
            }
            else if (Time.time - lastProgressTime >= Mathf.Max(1f, stuckRetrySeconds))
            {
                if (showDebugLog && Time.time - lastDestinationWarningTime >= 3f)
                {
                    lastDestinationWarningTime = Time.time;
                    Debug.LogWarning($"[Stage2 Move] {name}: {stuckRetrySeconds:F1}초 동안 이동 없음. " +
                        $"Waypoint[{currentIndex}], Speed={agent.speed:F1}, " +
                        $"Status={agent.pathStatus}, Remaining={agent.remainingDistance}", this);
                }
                destinationAssigned = false;
                agent.ResetPath();
                nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
                lastProgressTime = Time.time;
                return;
            }
        }
        else
        {
            lastProgressPosition = agent.nextPosition;
            lastProgressTime = Time.time;
        }

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError($"[Stage2 Move] {name}: 이동 경로 오류={agent.pathStatus}, Waypoint[{currentIndex}]", this);
            destinationAssigned = false;
            agent.ResetPath();
            nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
            return;
        }

        // remainingDistance는 경로가 비거나 갱신될 때 0일 수 있습니다.
        // 'NavMesh상 실제 목적지와의 XZ/Y거리'로만 도착을 확정합니다.
        if (ReachedActiveWaypoint())
        {
            currentIndex++;
            if (currentIndex < currentPath.Length)
                SetNextDestination();
            else
                OnReachGoal();
            return;
        }

        // 목적지가 남았는데 경로가 소실되었다면 제자리 정지 대신 다시 지정합니다.
        if (!agent.hasPath && !agent.pathPending && Time.time >= nextDestinationRetryTime)
        {
            destinationAssigned = false;
            SetNextDestination();
            return;
        }
        UpdateMonsterRotation();
    }

    private bool ReachedActiveWaypoint()
    {
        if (!hasActiveWaypointNavPosition || agent == null || !agent.enabled ||
            !agent.isOnNavMesh || agent.pathPending)
            return false;

        float horizontal = HorizontalDistance(agent.nextPosition, activeWaypointNavPosition);
        float vertical = Mathf.Abs(agent.nextPosition.y - activeWaypointNavPosition.y);
        float reach = Mathf.Max(0.1f, waypointReachDistance, agent.stoppingDistance);
        return horizontal <= reach && vertical <= Mathf.Max(0.75f, agent.height);
    }

    private bool ReachedFinalWaypointPosition()
    {
        if (!hasFinalWaypointNavPosition || agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        float horizontal = HorizontalDistance(agent.nextPosition, finalWaypointNavPosition);
        float vertical = Mathf.Abs(agent.nextPosition.y - finalWaypointNavPosition.y);
        return horizontal <= Mathf.Max(waypointReachDistance, goalArrivalHorizontalTolerance) &&
               vertical <= Mathf.Max(0.1f, goalArrivalVerticalTolerance);
    }

    // 수동 동기화가 켜진 Worm_2에 대해서만 NavMesh의 계산 결과를 루트에 반영.
    // NavMeshAgent.updatePosition은 위 Awake/Initialize에서 false로 설정됩니다.
    private void LateUpdate()
    {
        // Trojan은 애니메이션 평가 이후 루트 방향만 갱신합니다. 경로/위치는 변경하지 않습니다.
        if ((IsTrojan || IsSpyware) && !initializationFailed && !hasFinished && !isAttacking &&
            agent != null && agent.enabled && agent.isOnNavMesh &&
            (enemyStats == null || !enemyStats.IsDeadCheck()))
            UpdateMonsterRotation(true);

        if (!IsWorm2 || !manualWormPositionSync || initializationFailed || hasFinished || isAttacking)
            return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        Vector3 navPosition = agent.nextPosition;
        if ((transform.position - navPosition).sqrMagnitude > 0.000001f)
            transform.position = navPosition;
    }

    private void DiagnoseWorm2Movement()
    {
        if (!IsWorm2 || !diagnoseStationaryWorm || agent == null ||
            !agent.enabled || !agent.isOnNavMesh || isAttacking || hasFinished)
            return;
        if (Time.time < nextWormDiagnosticTime) return;

        nextWormDiagnosticTime = Time.time + Mathf.Max(1f, wormDiagnosticInterval);
        float rootMovement = HorizontalDistance(transform.position, lastWormDiagnosticRootPosition);
        float navMovement = HorizontalDistance(agent.nextPosition, lastWormDiagnosticAgentPosition);
        lastWormDiagnosticRootPosition = transform.position;
        lastWormDiagnosticAgentPosition = agent.nextPosition;

        // 정상적으로 이동 중인 웜에는 불필요한 로그를 남기지 않습니다.
        if (rootMovement >= 0.2f || agent.speed <= 0.1f) return;

        Rigidbody body = GetComponent<Rigidbody>();
        Animator anim = GetComponentInChildren<Animator>();
        string bodyInfo = body == null ? "없음" :
            $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, Constraints={body.constraints}";
        string animInfo = anim == null ? "없음" :
            $"RootMotion={anim.applyRootMotion}, Enabled={anim.enabled}";
        string nextPoint = currentPath != null && currentIndex >= 0 &&
                           currentIndex < currentPath.Length && currentPath[currentIndex] != null
            ? currentPath[currentIndex].position.ToString() : "없음";

        Debug.LogWarning(
            $"[Stage2 Worm 이동 진단] {name} ID={enemyStats.enemyID}, " +
            $"경로={(pathIndex == 0 ? "A" : "B")}, Waypoint[{currentIndex}]={nextPoint}\n" +
            $"Enemy속도={enemyStats.GetCurrentSpeed():F2}, Agent속도={agent.speed:F2}, " +
            $"Stun={enemyStats.isStunned}, Cheat배율={CheatManager.MonsterSpeedMultiplier:F2}\n" +
            $"NavMesh={agent.isOnNavMesh}, Stopped={agent.isStopped}, HasPath={agent.hasPath}, " +
            $"Pending={agent.pathPending}, PathStatus={agent.pathStatus}, Remaining={agent.remainingDistance}\n" +
            $"Velocity={agent.velocity}, Desired={agent.desiredVelocity}, " +
            $"Root={transform.position}, NextPosition={agent.nextPosition}\n" +
            $"최근 루트 수평이동={rootMovement:F3}, Agent 시뮬레이션 이동={navMovement:F3}, " +
            $"ManualSync={manualWormPositionSync}, UpdatePosition={agent.updatePosition}\n" +
            $"Rigidbody={bodyInfo}, Animator={animInfo}\n" +
            $"최근 목적지 오류={lastDestinationFailure}", this);
    }

    private void ApplyMonsterSpeed()
    {
        float baseSpeed = enemyStats != null ? enemyStats.GetCurrentSpeed() : 3.5f;
        agent.speed = Mathf.Max(0f, (isDashing ? baseSpeed * dashMultiplier : baseSpeed) * CheatManager.MonsterSpeedMultiplier);
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;
    }

    private void UpdateMonsterRotation(bool latePass = false)
    {
        if ((IsTrojan || IsSpyware) && !latePass) return;
        Vector3 direction = (IsTrojan || IsSpyware) ? agent.velocity : agent.desiredVelocity;
        direction.y = 0f;
        if ((IsTrojan || IsSpyware) && direction.sqrMagnitude <= 0.01f)
        {
            direction = agent.desiredVelocity;
            direction.y = 0f;
        }
        if (direction.sqrMagnitude <= 0.01f) return;
        float yaw = IsTrojan ? trojanYawOffset : (IsSpyware ? spywareYawOffset : rotationOffset);
        Quaternion target = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * rotationSpeed);
    }

    public void TriggerDash(float multiplier, float duration)
    {
        if (initializationFailed || isDashing || hasFinished || isAttacking) return;
        StartCoroutine(DashRoutine(multiplier, duration));
    }

    private IEnumerator DashRoutine(float multiplier, float duration)
    {
        isDashing = true;
        dashMultiplier = multiplier;
        yield return new WaitForSeconds(duration);
        dashMultiplier = 1f;
        isDashing = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Goal")) return;

        // Worm_2처럼 콜라이더가 긴 모델은 Goal과 접촉하더라도
        // 몸통 끝이 스쳐 닿았을 뿐 실제 루트가 목적지에 도착하지 않았을 수 있습니다.
        // OnReachGoal에서 마지막 웨이포인트와 실제 거리까지 검증합니다.
        OnReachGoal();
    }

    // 소환점 부근의 거대한 Goal 트리거/긴 웜 콜라이더로 인한 조기 공격 방지.
    // CalculatePath로 확정한 마지막 NavMesh 웨이포인트를 기준으로 검사합니다.
    private bool HasActuallyReachedFinalWaypoint(out string reason)
    {
        reason = "";
        if (!requireFinalWaypointForAttack) return true;

        if (currentPath == null || currentPath.Length < 2)
        {
            reason = "아직 이동 경로가 준비되지 않음";
            return false;
        }

        int lastIndex = currentPath.Length - 1;
        if (currentIndex < lastIndex)
        {
            reason = $"중간 경유지 이동 중 (현재={currentIndex}, 마지막={lastIndex})";
            return false;
        }

        if (!hasFinalWaypointNavPosition)
        {
            reason = "마지막 웨이포인트의 NavMesh 좌표가 아직 확정되지 않음";
            return false;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            reason = "NavMeshAgent 연결 안 됨";
            return false;
        }

        Vector3 currentPos = agent.nextPosition;
        float horizontal = HorizontalDistance(currentPos, finalWaypointNavPosition);
        float vertical = Mathf.Abs(currentPos.y - finalWaypointNavPosition.y);
        float horizontalLimit = Mathf.Max(waypointReachDistance, goalArrivalHorizontalTolerance);
        float verticalLimit = Mathf.Max(0.1f, goalArrivalVerticalTolerance);

        if (horizontal > horizontalLimit || vertical > verticalLimit)
        {
            reason = $"마지막 목적지까지 수평={horizontal:F2}m/{horizontalLimit:F2}m, " +
                     $"높이={vertical:F2}m/{verticalLimit:F2}m, " +
                     $"현재={currentPos}, 최종 목적지={finalWaypointNavPosition}";
            return false;
        }

        return true;
    }

    public void OnReachGoal()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (Time.time - spawnTime < 1f) return;

        if (!HasActuallyReachedFinalWaypoint(out string reason))
        {
            if (logEarlyGoalTriggers && Time.time - lastEarlyGoalWarningTime >= 3f)
            {
                lastEarlyGoalWarningTime = Time.time;
                Debug.LogWarning($"[Stage2 Move] {name}: 기지 조기 공격 차단. {reason}", this);
            }
            return;
        }

        StartCoroutine(AttackGoalRoutine());
    }

    private IEnumerator AttackGoalRoutine()
    {
        isAttacking = true;
        destinationAssigned = false;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (enemyAnimation != null) enemyAnimation.PlayAttack();
        if (showDebugLog) Debug.Log($"[Stage2 Move] 중앙 타워 공격: {name}", this);
        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration));
        if (enemyStats != null && enemyStats.IsDeadCheck()) yield break;

        hasFinished = true;
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
        Destroy(gameObject);
    }
}
