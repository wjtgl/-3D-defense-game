using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
// Animator / 일반 스크립트의 위치 변경 이후 웜 좌표를 동기화한다.
[DefaultExecutionOrder(500)]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 (0=A, 1=B)")]
    public int pathIndex = 0;

    [Header("스폰 NavMesh 탐색")]
    [Min(0.05f)] public float navMeshSearchRadius = 1f;
    [Min(0f)] public float maxHeightDifference = 0.75f;

    [Header("웨이포인트 NavMesh 탐색")]
    [Tooltip("웨이포인트 X/Z에서 허용하는 최대 수평 오차")]
    [Min(0.05f)] public float waypointHorizontalTolerance = 1f;
    [Tooltip("웨이포인트와 실제 길 표면 사이에 허용하는 높이 차이")]
    [Min(0f)] public float waypointVerticalTolerance = 3f;
    [Min(0.1f)] public float waypointReachDistance = 0.5f;
    [Min(0f)] public float firstWaypointSkipDistance = 0.75f;

    [Header("스테이지 3 경로 보정")]
    [Tooltip("실제 NavMesh가 웨이포인트보다 아래에 있는 맵을 위한 높이별 검사 간격")]
    [Min(0.1f)] public float waypointHeightProbeStep = 0.5f;
    [Tooltip("목적지에 이미 가까우면 다음 포인트로 이동")]
    public bool skipReachedWaypoint = true;
    [Tooltip("목적지 경로는 있지만 일정 시간 이동하지 않으면 다시 경로 요청")]
    [Min(1f)] public float stuckRetrySeconds = 3f;

    [Header("목적지 탐색 실패 재시도")]
    [Tooltip("NavMesh 목적지 설정에 실패하면 이 간격으로 다시 탐색")]
    [Min(0.1f)] public float destinationRetryInterval = 1f;
    [Tooltip("목적지를 찾지 못했을 때 경고 로그 출력")]
    public bool logDestinationFailures = true;

    [Header("회전")]
    public float rotationSpeed = 12f;
    public float rotationOffset = -90f;

    [Header("Trojan 전용 바라보는 방향 (20031~20033)")]
    [Tooltip("Trojan 루트의 Y축 방향 보정. Enemy의 Body001 모델 보정과 별개입니다. 실행 중 이 값을 조절할 수 있습니다.")]
    public float trojanYawOffset = 0f;
    private bool IsTrojan => enemyStats != null && enemyStats.enemyID >= 20031 && enemyStats.enemyID <= 20033;

    [Header("MALLOX 전용 바라보는 방향")]
    [Tooltip("MALLOX에만 적용되는 Y축 보정. Enemy의 모델 X축 -90과 Base Offset은 변경하지 않습니다. 실행 중 조절 가능합니다.")]
    public float malloxYawOffset = 0f;
    private bool IsMallox => (enemyStats != null && enemyStats.enemyID == 20051) ||
        GetComponent<MidBossMallox>() != null;

    [Header("중앙 타워 공격")]
    [Min(0f)] public float attackDuration = 1.5f;

    [Header("디버그")]
    public bool showDebugLog = true;

    private NavMeshAgent agent;
    private Enemy enemyStats;
    private EnemyAnimation enemyAnimation;
    private Transform[] currentPath;
    private int currentIndex;
    private bool hasFinished;
    private bool isAttacking;
    private bool isDashing;
    private bool destinationAssigned;
    private bool initializationFailed;
    private float dashMultiplier = 1f;
    private float spawnTime;
    private float nextDestinationRetryTime;
    private int destinationFailureCount;
    private Vector3 lastProgressPosition;
    private float lastProgressTime;
    private string lastFailureReason = "";

    // Stage 2의 MALLOX(20051)에만 적용되는 보호/진단.
    private bool isStage2Mallox;
    private Vector3 currentDestination;
    private Vector3 finalWaypointDestination;
    private bool hasFinalWaypointDestination;
    private float nextStage2DiagnosticTime;
    private float nextStage2GoalWarningTime = -999f;
    private Vector3 lastStage2DiagnosticPosition;
    private Vector3 lastStage2DiagnosticNavPosition;

    [Header("Stage 2 MALLOX 전용 이동 동기화")]
    [Tooltip("스테이지 2의 MALLOX만 NavMeshAgent.nextPosition을 루트 Transform에 반영합니다. Stage 1/3과 다른 몬스터에는 영향을 주지 않습니다.")]
    public bool stage2MalloxManualPositionSync = true;

    [Header("Stage 3 A/B 이동 복구")]
    [Tooltip("Stage 3의 일반 몬스터 루트 위치를 NavMeshAgent 시뮬레이션 위치와 동기화합니다.")]
    public bool stage3ManualPositionSync = true;
    [Tooltip("Stage 3 몬스터의 Rigidbody 중력/위치 고정 및 Animator Root Motion 충돌을 방지합니다.")]
    public bool stage3FixPhysicsAndRootMotion = true;
    [Tooltip("Stage 3 이동 포인트가 도로 NavMesh에서 조금 벗어났을 때 수평 탐색 허용치")]
    [Min(0.1f)] public float stage3HorizontalTolerance = 2f;
    [Tooltip("Stage 3 이동 포인트와 NavMesh 높이 차이 허용치")]
    [Min(0.1f)] public float stage3VerticalTolerance = 5f;
    [Tooltip("Stage 3은 마지막 웨이포인트에 도달하기 전에 Goal 접촉으로 정지하지 않습니다.")]
    public bool stage3RequireFinalWaypointForGoal = true;
    [Min(0.1f)] public float stage3GoalReachHorizontal = 1.25f;
    [Min(0.1f)] public float stage3GoalReachVertical = 2f;

    private bool isStage3NormalMovement;
    private bool isStage3Mallox;
    private float nextMalloxResumeWarningTime;
    private float nextStage3DiagnosticTime;
    private float nextStage3GoalWarningTime = -999f;
    private Vector3 lastStage3DiagnosticRoot;
    private Vector3 lastStage3DiagnosticAgent;


    [Header("웜(20011~20013) 이동 진단")]
    [Tooltip("웜 애니메이션이 NavMeshAgent의 이동을 덮어쓰지 않도록 Root Motion을 끕니다.")]
    public bool disableWormRootMotion = true;
    [Tooltip("움직이지 않는 웜의 실제 이동 상태를 일정 시간마다 Console에 출력합니다.")]
    public bool diagnoseStationaryWorm = true;
    [Min(1f)] public float wormDiagnosticInterval = 3f;
    private float nextWormDiagnosticTime;
    private Vector3 lastWormDiagnosticPosition;
    private Vector3 lastWormDiagnosticSimPosition;
    private float nextWormPhysicsWarningTime;

    [Header("웜 전용 NavMesh 위치 동기화")]
    [Tooltip("Agent 시뮬레이션 위치를 LateUpdate에서 Transform에 적용합니다. 웜의 위치를 다른 컴포넌트가 덮어쓸 때 대응합니다.")]
    public bool wormManualPositionSync = true;

    private bool IsWorm => enemyStats != null &&
        enemyStats.enemyID >= 20011 && enemyStats.enemyID <= 20013;


    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        enemyAnimation = GetComponent<EnemyAnimation>();

        // Worm_1~3: NavMeshAgent와 물리 Rigidbody가 루트 이동을 동시에 제어하지 않도록 설정.
        // FreezeRotation은 유지하되 FreezePosition/FreezeAll은 해제한다.
        // 다른 몬스터의 Rigidbody 설정은 건드리지 않는다.
        if (IsWorm)
            ConfigureWormRigidbody();

        if (IsWorm && disableWormRootMotion)
        {
            foreach (Animator animator in GetComponentsInChildren<Animator>(true))
                animator.applyRootMotion = false;
        }


        MonsterMovement_Stage2 stage2Movement = GetComponent<MonsterMovement_Stage2>();
        if (IsMallox)
        {
            // enemyID를 MidBossMallox.Awake가 아직 설정하지 않은 순서에도 대응합니다.
            if (enemyStats != null) enemyStats.enemyID = 20051;
            if (stage2Movement != null) stage2Movement.enabled = false;
            ConfigureMalloxPhysicsAndAnimation();
        }
        else if (stage2Movement != null)
        {
            initializationFailed = true;
            Debug.LogError($"[MonsterMovement] {name}: 이동 스크립트 중복. 프리팹에서 하나만 남겨주세요.", this);
            enabled = false;
            return;
        }

        agent.enabled = false;
        agent.updateRotation = false;
        agent.updateUpAxis = true;
        // 웜은 Agent의 경로 시뮬레이션과 Transform 갱신을 분리한다.
        // 비웜 몬스터는 기존 NavMeshAgent 자동 위치 동기화 유지.
        agent.updatePosition = !IsWorm || !wormManualPositionSync;
        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.1f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    // 런타임에 프리팹의 Rigidbody가 FreezeAll로 설정되어 있어도 안전하게 수정한다.
    private void ConfigureWormRigidbody(bool reportChange = true)
    {
        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null) return;

        bool needsFix = !body.isKinematic || body.useGravity ||
            (body.constraints & (RigidbodyConstraints.FreezePositionX |
                                 RigidbodyConstraints.FreezePositionY |
                                 RigidbodyConstraints.FreezePositionZ)) != 0;

        body.isKinematic = true;
        body.useGravity = false;
        body.constraints &= ~(RigidbodyConstraints.FreezePositionX |
                              RigidbodyConstraints.FreezePositionY |
                              RigidbodyConstraints.FreezePositionZ);

        if (needsFix && showDebugLog)
        {
            if (reportChange)
                Debug.Log($"[MonsterMovement] {name}: Worm Rigidbody 자동 보정 완료. " +
                          $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, " +
                          $"Constraints={body.constraints}", this);
            else if (Time.time >= nextWormPhysicsWarningTime)
            {
                nextWormPhysicsWarningTime = Time.time + 3f;
                Debug.LogWarning($"[MonsterMovement] {name}: 실행 중 Rigidbody 설정이 다시 변경되어 복원했습니다. " +
                    "다른 스크립트의 Rigidbody 설정 변경 여부를 확인하세요.", this);
            }
        }
    }

    private void Start()
    {
        if (initializationFailed) return;
        // 다른 컴포넌트의 Awake가 물리 설정을 바꿨을 수도 있어 Start에서 재확인.
        if (IsWorm) ConfigureWormRigidbody();
        if (IsMallox) ConfigureMalloxPhysicsAndAnimation();
        spawnTime = Time.time;
        StartCoroutine(InitializeMovement());
    }

    private void FixedUpdate()
    {
        // 다른 스크립트가 Start / FixedUpdate 등에서 물리 설정을 덮어쓴 경우 복구.
        // 웜에만 적용하며 다른 몬스터는 전혀 변경하지 않는다.
        if (IsWorm && !initializationFailed)
            ConfigureWormRigidbody(false);
    }

    private void LateUpdate()
    {
        // 스테이지 2 MALLOX도 웜과 동일하게 NavMesh 시뮬레이션 좌표를 사용합니다.
        // 단, 스테이지 1/3 MALLOX와 다른 몬스터들의 기존 이동은 변경하지 않습니다.
        bool manualSync = (IsWorm && wormManualPositionSync) ||
                          (isStage2Mallox && stage2MalloxManualPositionSync) ||
                          (isStage3NormalMovement && stage3ManualPositionSync);
        if (initializationFailed || hasFinished || isAttacking ||
            (enemyStats != null && enemyStats.IsDeadCheck()))
            return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        if (manualSync)
        {
            if (agent.updatePosition) agent.updatePosition = false;
            transform.position = agent.nextPosition;
        }
        // Animator의 프레임 평가 이후 루트의 수평 방향만 보정합니다.
        if (IsMallox || IsTrojan) UpdateMonsterRotation(true);
    }

    private IEnumerator InitializeMovement()
    {
        yield return null; // Waypoints가 pathIndex 설정하도록 한 프레임 대기
        if (!isActiveAndEnabled || initializationFailed) yield break;

        if (pathIndex != 0 && pathIndex != 1)
        {
            Debug.LogError($"[MonsterMovement] {name}: pathIndex {pathIndex} 오류 (0=A, 1=B).", this);
            yield break;
        }

        // MALLOX는 Stage 2에서는 Stage2 전용 경로, Stage 3에서는 기존 Waypoints 사용.
        // 반드시 현재 몬스터가 생성된 씬의 관리자만 조회합니다.
        Waypoints_Stage2 stage2InScene = Waypoints_Stage2.Instance;
        bool stage2BySceneName = gameObject.scene.name.Contains("Stage 2") ||
                                 gameObject.scene.name.Contains("Stage2");
        bool stage2ByGameManager = GameManager.instance != null &&
                                   GameManager.instance.currentStageID == 40001;
        isStage2Mallox = enemyStats != null && enemyStats.enemyID == 20051 &&
            (stage2BySceneName ||
             (stage2ByGameManager && stage2InScene != null &&
              stage2InScene.gameObject.scene == gameObject.scene));

        // LOCKBIT(20052)는 BossDiamondMovement가 별도로 움직이므로 대상에서 제외.
        bool stage3Scene = gameObject.scene.name.Contains("Stage 3") ||
                           gameObject.scene.name.Contains("Stage3");
        isStage3NormalMovement = stage3Scene &&
            (enemyStats == null || enemyStats.enemyID != 20052) &&
            GetComponent<BossDiamondMovement>() == null;

        isStage3Mallox = isStage3NormalMovement &&
            enemyStats != null && enemyStats.enemyID == 20051;
        if (isStage3Mallox)
        {
            // Stage 3 MALLOX는 B 소환 위치와 같은 B 경로를 사용합니다.
            pathIndex = 1;
            Debug.Log($"[Stage3 MALLOX] B 경로 초기화 시작. BaseOffset={agent.baseOffset}, " +
                      $"루트={transform.position}, AgentEnabled={agent.enabled}", this);
        }

        if (isStage2Mallox)
        {
            pathIndex = 0; // Stage 2 MALLOX: A 소환과 A 이동을 일치시킵니다.
            Waypoints_Stage2 stage2 = Waypoints_Stage2.Instance;
            if (stage2 == null || stage2.gameObject.scene != gameObject.scene)
            {
                Debug.LogError($"[Stage2 MALLOX] 현재 씬의 Waypoints_Stage2 없음: {gameObject.scene.name}", this);
                yield break;
            }

            Transform parent = pathIndex == 0 ? stage2.wayPointA : stage2.wayPointB;
            if (parent == null || parent.childCount < 2)
            {
                Debug.LogError($"[Stage2 MALLOX] {(pathIndex == 0 ? "A" : "B")} 경로 부모 또는 자식 포인트 부족", stage2);
                yield break;
            }
            currentPath = new Transform[parent.childCount];
            for (int i = 0; i < currentPath.Length; i++) currentPath[i] = parent.GetChild(i);

            // Stage 2 지형의 포인트-NavMesh 오차에 맞춘 탐색 (Stage 1/3은 변경하지 않음).
            waypointHorizontalTolerance = Mathf.Max(waypointHorizontalTolerance, 3f);
            waypointVerticalTolerance = Mathf.Max(waypointVerticalTolerance, 5f);
            ConfigureStage2MalloxPhysicsAndAnimation();
            Debug.Log($"[Stage2 MALLOX] 전용 경로 등록: {(pathIndex == 0 ? "A" : "B")}, " +
                      $"포인트={currentPath.Length}, 수평허용={waypointHorizontalTolerance}, " +
                      $"높이허용={waypointVerticalTolerance}, 수동동기화={stage2MalloxManualPositionSync}", this);
        }
        else
        {
            // A=Left, B=Right. 반드시 이 인스턴스와 동일한 씬에서 경로를 가져옵니다.
            Waypoints waypoints = Waypoints.Instance;
            if (isStage3NormalMovement &&
                (waypoints == null || waypoints.gameObject.scene != gameObject.scene))
            {
                foreach (Waypoints candidate in FindObjectsByType<Waypoints>(FindObjectsSortMode.None))
                {
                    if (candidate != null && candidate.gameObject.scene == gameObject.scene)
                    {
                        waypoints = candidate;
                        break;
                    }
                }
            }

            if (isStage3NormalMovement &&
                (waypoints == null || waypoints.gameObject.scene != gameObject.scene))
            {
                Debug.LogError($"[Stage3 A/B] 현재 씬 '{gameObject.scene.name}'에 Waypoints가 없습니다.", this);
                yield break;
            }

            currentPath = waypoints != null && waypoints.gameObject.scene == gameObject.scene
                ? waypoints.GetPath(pathIndex)
                : (pathIndex == 0 ? Waypoints.path1Points : Waypoints.path2Points);

            if (isStage3NormalMovement)
            {
                waypointHorizontalTolerance = Mathf.Max(waypointHorizontalTolerance, stage3HorizontalTolerance);
                waypointVerticalTolerance = Mathf.Max(waypointVerticalTolerance, stage3VerticalTolerance);
                ConfigureStage3PhysicsAndAnimation();
                Debug.Log($"[Stage3 A/B] ID={(enemyStats != null ? enemyStats.enemyID : -1)}, " +
                          $"경로={(pathIndex == 0 ? "A/Left" : "B/Right")}, 포인트={(currentPath != null ? currentPath.Length : 0)}, " +
                          $"수평허용={waypointHorizontalTolerance}, 높이허용={waypointVerticalTolerance}, " +
                          $"수동동기화={stage3ManualPositionSync}", this);
            }
        }

        if (currentPath == null || currentPath.Length < 2)
        {
            Debug.LogError($"[MonsterMovement] {name}: A/B 경로에 최소 두 개의 포인트가 필요합니다.", this);
            yield break;
        }

        Vector3 originalSpawn = transform.position;
        if (!TryFindSpawnNavMesh(originalSpawn, out Vector3 validSpawn))
        {
            Debug.LogError($"[MonsterMovement] {name}: 스폰 NavMesh 없음. 위치={originalSpawn}, AgentType={agent.agentTypeID}", this);
            yield break;
        }

        transform.position = validSpawn;
        agent.enabled = true;
        if (!agent.isOnNavMesh)
        {
            Debug.LogError($"[MonsterMovement] {name}: NavMeshAgent 연결 실패. 위치={validSpawn}", this);
            agent.enabled = false;
            yield break;
        }

        // 웜 + Stage 2 MALLOX만 수동 위치 동기화. Stage 1/3은 기존 동작 유지.
        bool useManualSync = (IsWorm && wormManualPositionSync) ||
                             (isStage2Mallox && stage2MalloxManualPositionSync) ||
                             (isStage3NormalMovement && stage3ManualPositionSync);
        if (useManualSync)
        {
            agent.updatePosition = false;
            agent.nextPosition = validSpawn;
        }

        agent.isStopped = false;
        agent.ResetPath();
        ApplyMonsterSpeed();

        // SpawnPoint와 첫 웨이포인트가 거의 겹치면 처음으로 되돌아가지 않음.
        // 첫 지점의 PathComplete 실패 때문에 두 번째 지점으로 못 가는 상황 방지.
        currentIndex = 0;
        if (currentPath[0] != null)
        {
            Vector3 first = currentPath[0].position;
            if (HorizontalDistance(validSpawn, first) <= firstWaypointSkipDistance &&
                Mathf.Abs(validSpawn.y - first.y) <= Mathf.Max(waypointVerticalTolerance, maxHeightDifference))
                currentIndex = 1;
        }
        nextWormDiagnosticTime = Time.time + Mathf.Max(1f, wormDiagnosticInterval);
        lastWormDiagnosticPosition = transform.position;
        lastWormDiagnosticSimPosition = agent.nextPosition;
        lastProgressPosition = agent.nextPosition;
        lastProgressTime = Time.time;
        if (isStage2Mallox)
        {
            nextStage2DiagnosticTime = Time.time + 3f;
            lastStage2DiagnosticPosition = transform.position;
            lastStage2DiagnosticNavPosition = agent.nextPosition;
        }
        if (isStage3NormalMovement)
        {
            nextStage3DiagnosticTime = Time.time + 3f;
            lastStage3DiagnosticRoot = transform.position;
            lastStage3DiagnosticAgent = agent.nextPosition;
        }

        if (showDebugLog)
            Debug.Log($"[MonsterMovement] 초기화 성공 {name}: 생성={originalSpawn}, NavMesh={validSpawn}, 경로={(pathIndex == 0 ? "A" : "B")}, 첫 이동점={currentIndex}", this);

        SetNextDestination();
    }

    private NavMeshQueryFilter GetFilter()
    {
        return new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
    }

    private bool TryFindSpawnNavMesh(Vector3 request, out Vector3 result)
    {
        result = request;
        if (isStage2Mallox || isStage3Mallox)
            return TryFindMalloxSpawnSurface(request, out result);

        if (!NavMesh.SamplePosition(request, out NavMeshHit hit, navMeshSearchRadius, GetFilter()))
            return false;
        if (Mathf.Abs(request.y - hit.position.y) > maxHeightDifference)
            return false;
        result = hit.position;
        return true;
    }

    // Base Offset이 있는 MALLOX의 루트를 도로 표면으로 다시 찾을 때,
    // 검색 반경 전체를 키우는 대신 같은 X/Z를 중심으로 높이만 탐색합니다.
    private bool TryFindMalloxSpawnSurface(Vector3 request, out Vector3 result)
    {
        result = request;
        float radius = Mathf.Max(0.05f, navMeshSearchRadius);
        float offsetAllowance = Mathf.Abs(agent.baseOffset) *
            Mathf.Max(1f, Mathf.Abs(transform.lossyScale.y));
        float verticalLimit = Mathf.Max(0f, maxHeightDifference) + offsetAllowance;
        float step = Mathf.Max(0.1f, waypointHeightProbeStep);
        int count = Mathf.CeilToInt(verticalLimit / step);
        float bestScore = float.PositiveInfinity;
        NavMeshQueryFilter filter = GetFilter();

        for (int i = -count; i <= count; i++)
        {
            Vector3 probe = request + Vector3.up * (i * step);
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, radius, filter))
                continue;
            float horizontal = HorizontalDistance(request, hit.position);
            float vertical = Mathf.Abs(request.y - hit.position.y);
            if (horizontal > radius || vertical > verticalLimit)
                continue;
            float score = horizontal * 4f + vertical;
            if (score >= bestScore) continue;
            bestScore = score;
            result = hit.position;
        }
        return !float.IsPositiveInfinity(bestScore);
    }

    // NavMesh 목적지는 도로 좌표이고 Agent/루트에는 높이 보정이 포함될 수 있습니다.
    private float DestinationHeightTolerance(float originalTolerance)
    {
        if (!isStage2Mallox && !isStage3Mallox) return originalTolerance;
        float offsetAllowance = Mathf.Abs(agent.baseOffset) *
            Mathf.Max(1f, Mathf.Abs(transform.lossyScale.y));
        return Mathf.Max(originalTolerance, offsetAllowance + 0.5f);
    }

    private bool ReachedMalloxDestination()
    {
        float reach = Mathf.Max(waypointReachDistance, agent.stoppingDistance);
        return HorizontalDistance(agent.nextPosition, currentDestination) <= reach &&
            Mathf.Abs(agent.nextPosition.y - currentDestination.y) <=
                DestinationHeightTolerance(Mathf.Max(0.5f, agent.height));
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    // 높이가 다른 빈 웨이포인트를 실제 NavMesh 표면으로 투영한다.
    // 수평/수직 허용치와 현재 Agent에서의 연결성을 반드시 통과해야 한다.
    private bool TryFindWaypointDestination(Vector3 request, out Vector3 result, out string reason)
    {
        result = request;
        reason = "연결 가능한 목적지 없음";
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            reason = "NavMeshAgent가 NavMesh에 연결되지 않음";
            return false;
        }

        NavMeshQueryFilter filter = GetFilter();
        float horizontalLimit = Mathf.Max(0.05f, waypointHorizontalTolerance);
        float verticalLimit = Mathf.Max(0f, waypointVerticalTolerance);
        float step = Mathf.Max(0.1f, waypointHeightProbeStep);
        int count = Mathf.CeilToInt(verticalLimit / step);
        float bestScore = float.PositiveInfinity;
        bool anySample = false, withinLimits = false, completePath = false;
        Vector3 closestSample = Vector3.zero;
        float closestScore = float.PositiveInfinity;
        NavMeshPath path = new NavMeshPath();

        // Y가 높게 저장된 경로라도 X/Z는 그대로 유지하면서
        // 위/아래를 조사해 다른 차선의 NavMesh를 잡지 않도록 한다.
        for (int i = -count; i <= count; i++)
        {
            Vector3 probe = new Vector3(request.x, request.y + i * step, request.z);
            EvaluateWaypointCandidate(probe, request, filter, path,
                horizontalLimit, verticalLimit, ref anySample, ref withinLimits,
                ref completePath, ref bestScore, ref closestScore,
                ref closestSample, ref result);
        }

        // 웨이포인트 높이와 실제 도로 높이가 다를 때 현재 Agent 높이도 확인.
        Vector3 agentHeightProbe = new Vector3(request.x, agent.nextPosition.y, request.z);
        EvaluateWaypointCandidate(agentHeightProbe, request, filter, path,
            horizontalLimit, verticalLimit, ref anySample, ref withinLimits,
            ref completePath, ref bestScore, ref closestScore,
            ref closestSample, ref result);

        if (completePath) return true;
        if (!anySample) reason = "해당 Agent Type의 NavMesh가 웨이포인트 근처에 없음 (Bake/좌표 확인)";
        else if (!withinLimits)
            reason = $"NavMesh 후보는 있으나 허용치 초과. 가장 가까운 후보={closestSample}, " +
                     $"수평={HorizontalDistance(request, closestSample):F2}/{horizontalLimit:F2}, " +
                     $"높이={Mathf.Abs(request.y - closestSample.y):F2}/{verticalLimit:F2}";
        else reason = "NavMesh 후보는 허용 범위 내에 있으나 현재 몬스터 위치에서 PathComplete 불가 (도로 연결/Bake 확인)";
        return false;
    }

    private void EvaluateWaypointCandidate(Vector3 probe, Vector3 request,
        NavMeshQueryFilter filter, NavMeshPath path, float horizontalLimit, float verticalLimit,
        ref bool anySample, ref bool withinLimits, ref bool completePath,
        ref float bestScore, ref float closestScore,
        ref Vector3 closestSample, ref Vector3 result)
    {
        if (!NavMesh.SamplePosition(probe, out NavMeshHit hit,
                Mathf.Max(0.1f, horizontalLimit), filter)) return;
        anySample = true;
        float flat = HorizontalDistance(request, hit.position);
        float height = Mathf.Abs(request.y - hit.position.y);
        float score = flat * 4f + height;
        if (score < closestScore)
        {
            closestScore = score;
            closestSample = hit.position;
        }
        if (flat > horizontalLimit || height > verticalLimit) return;
        withinLimits = true;
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            return;
        completePath = true;
        if (score < bestScore)
        {
            bestScore = score;
            result = hit.position;
        }
    }

    private void SetNextDestination()
    {
        destinationAssigned = false;
        nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
        if (currentPath == null || currentIndex >= currentPath.Length) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        Transform waypoint = currentPath[currentIndex];
        if (waypoint == null)
        {
            Debug.LogError($"[MonsterMovement] {name}: Waypoint[{currentIndex}]가 비어 있습니다.", this);
            return;
        }

        if (!TryFindWaypointDestination(waypoint.position, out Vector3 destination, out string reason))
        {
            lastFailureReason = reason;
            destinationFailureCount++;
            if (logDestinationFailures && (destinationFailureCount == 1 || destinationFailureCount % 5 == 0))
                Debug.LogWarning(
                    $"[MonsterMovement] {name}: Waypoint[{currentIndex}] 목적지 탐색 실패 ({destinationFailureCount}회)\n" +
                    $"Waypoint={waypoint.position}, Agent위치={agent.nextPosition}\n" +
                    $"수평허용={waypointHorizontalTolerance}, 수직허용={waypointVerticalTolerance}\n" +
                    $"원인={reason} / {destinationRetryInterval:F1}초 후 재시도", this);
            return;
        }

        currentDestination = destination;
        if ((isStage2Mallox || isStage3NormalMovement) &&
            currentIndex == currentPath.Length - 1)
        {
            finalWaypointDestination = destination;
            hasFinalWaypointDestination = true;
        }

        // 현재 위치에 이미 도착한 웨이포인트는 즉시 건너뛴다.
        // 반복/중복 배치된 포인트가 있어도 시작점에서 무한 정지하지 않게 한다.
        if (skipReachedWaypoint && HorizontalDistance(agent.nextPosition, destination) <= waypointReachDistance &&
            Mathf.Abs(agent.nextPosition.y - destination.y) <= DestinationHeightTolerance(Mathf.Max(0.5f, agent.height)))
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
            destinationFailureCount++;
            if (logDestinationFailures && (destinationFailureCount == 1 || destinationFailureCount % 5 == 0))
                Debug.LogWarning($"[MonsterMovement] {name}: SetDestination 실패 ({destinationFailureCount}회). 목적지={destination} / 재시도 예정", this);
        }
        else
        {
            destinationFailureCount = 0;
            lastFailureReason = "";
            lastProgressPosition = agent.nextPosition;
            lastProgressTime = Time.time;
            if (showDebugLog)
                Debug.Log($"[MonsterMovement] {name}: Waypoint[{currentIndex}] 원본={waypoint.position} → NavMesh={destination}", this);
        }
    }

    private void Update()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        ApplyMonsterSpeed();
        DiagnoseWormMovement();
        DiagnoseStage2Mallox();
        DiagnoseStage3Movement();

        // Stage 2 MALLOX만: 마지막 포인트 도착 처리가 거부된 경우
        // 정지 상태가 고착되지 않도록 마지막 목적지로 다시 이동.
        if ((isStage2Mallox || isStage3NormalMovement) &&
            currentPath != null && currentIndex >= currentPath.Length)
        {
            OnReachGoal();
            return;
        }

        // 최초 목적지 탐색 실패, SetDestination 실패, 경로 끊김 시 다시 시도.
        // 기존 코드는 destinationAssigned=false 상태에서 영구 정지했었다.
        if (!destinationAssigned)
        {
            if (Time.time >= nextDestinationRetryTime)
                SetNextDestination();
            return;
        }

        if (agent.pathPending) return;

        if (isStage2Mallox || isStage3Mallox)
        {
            // RemainingDistance가 Infinity이거나 도착 후 경로가 사라져도
            // 실제 목적지에 도착했다면 다음 포인트로 전환합니다.
            if (ReachedMalloxDestination())
            {
                currentIndex++;
                if (currentIndex < currentPath.Length)
                    SetNextDestination();
                else
                    OnReachGoal();
                return;
            }

            if (!agent.hasPath)
            {
                if (Time.time >= nextDestinationRetryTime)
                {
                    destinationAssigned = false;
                    SetNextDestination();
                }
                return;
            }

            // 공격/사망 상태는 위에서 제외하며 스턴과 속도 0은 유지합니다.
            if (agent.isStopped && enemyStats != null &&
                !enemyStats.isStunned && enemyStats.GetCurrentSpeed() > 0f)
            {
                agent.isStopped = false;
                if (showDebugLog && Time.time >= nextMalloxResumeWarningTime)
                {
                    nextMalloxResumeWarningTime = Time.time + 3f;
                    Debug.LogWarning($"[MALLOX 이동 복구] {gameObject.scene.name}: 공격/스턴 중이 아닌 Agent의 정지 상태를 해제했습니다.", this);
                }
            }
        }

        // Agent에 목적지가 있어도 장시간 제자리면 경로를 재계산한다.
        // 느려진 몬스터/스턴 상태는 정지로 오인하지 않는다.
        if (agent.speed > 0.1f && !agent.isStopped)
        {
            if (HorizontalDistance(lastProgressPosition, agent.nextPosition) > 0.15f)
            {
                lastProgressPosition = agent.nextPosition;
                lastProgressTime = Time.time;
            }
            else if (Time.time - lastProgressTime > stuckRetrySeconds)
            {
                if (logDestinationFailures)
                    Debug.LogWarning($"[MonsterMovement] {name}: {stuckRetrySeconds:F1}초 동안 이동 없음. " +
                        $"경로 재검사, PathStatus={agent.pathStatus}, Speed={agent.speed:F1}, " +
                        $"Waypoint[{currentIndex}], 위치={agent.nextPosition}", this);
                destinationAssigned = false;
                agent.ResetPath();
                nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
                lastProgressTime = Time.time;
                return;
            }
        }
        else
        {
            lastProgressTime = Time.time;
            lastProgressPosition = agent.nextPosition;
        }

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError($"[MonsterMovement] {name}: 이동 중 경로 이상 ({agent.pathStatus}), Waypoint={currentIndex}", this);
            destinationAssigned = false;
            agent.ResetPath();
            nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
            return;
        }

        float reach = Mathf.Max(waypointReachDistance, agent.stoppingDistance);
        // Stage 2 MALLOX에서 remainingDistance가 0이어도 실제 목적지와 멀면
        // 도착 처리하지 않습니다 (HasPath가 거짓인 프레임의 오판 방지).
        if ((isStage2Mallox || isStage3NormalMovement) &&
            (HorizontalDistance(agent.nextPosition, currentDestination) > Mathf.Max(0.8f, reach) ||
             Mathf.Abs(agent.nextPosition.y - currentDestination.y) > DestinationHeightTolerance(Mathf.Max(1f, agent.height))))
        {
            if (!agent.hasPath && Time.time >= nextDestinationRetryTime)
            {
                destinationAssigned = false;
                SetNextDestination();
            }
            UpdateMonsterRotation();
            return;
        }
        if (!float.IsInfinity(agent.remainingDistance) &&
            !float.IsNaN(agent.remainingDistance) &&
            agent.remainingDistance <= reach &&
            (!agent.hasPath || agent.velocity.sqrMagnitude < 0.01f ||
             agent.remainingDistance <= agent.stoppingDistance + 0.05f))
        {
            currentIndex++;
            if (currentIndex < currentPath.Length)
                SetNextDestination();
            else
                OnReachGoal();
            return;
        }
        UpdateMonsterRotation();
    }

    private void DiagnoseWormMovement()
    {
        if (!diagnoseStationaryWorm || !IsWorm || agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        if (Time.time < nextWormDiagnosticTime) return;

        nextWormDiagnosticTime = Time.time + Mathf.Max(1f, wormDiagnosticInterval);
        float movement = HorizontalDistance(transform.position, lastWormDiagnosticPosition);
        float simMovement = HorizontalDistance(agent.nextPosition, lastWormDiagnosticSimPosition);
        lastWormDiagnosticPosition = transform.position;
        lastWormDiagnosticSimPosition = agent.nextPosition;
        if (movement > 0.2f || isAttacking || hasFinished) return;

        Animator anim = GetComponentInChildren<Animator>();
        Rigidbody body = GetComponent<Rigidbody>();
        string animationInfo = anim == null ? "없음" :
            $"RootMotion={anim.applyRootMotion}, AnimatorEnabled={anim.enabled}";
        string physicsInfo = body == null ? "없음" :
            $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, Constraints={body.constraints}";
        string nextPoint = currentPath != null && currentIndex >= 0 && currentIndex < currentPath.Length && currentPath[currentIndex] != null
            ? currentPath[currentIndex].position.ToString() : "없음";

        Debug.LogWarning(
            $"[Worm 이동 진단] {name} ID={enemyStats.enemyID} 경로={(pathIndex == 0 ? "A" : "B")} " +
            $"Waypoint[{currentIndex}]={nextPoint}\n" +
            $"속도: Enemy={enemyStats.GetCurrentSpeed():F2}, Agent={agent.speed:F2}, " +
            $"Stun={enemyStats.isStunned}, Cheat배율={CheatManager.MonsterSpeedMultiplier:F2}\n" +
            $"NavMesh={agent.isOnNavMesh}, isStopped={agent.isStopped}, " +
            $"HasPath={agent.hasPath}, Pending={agent.pathPending}, PathStatus={agent.pathStatus}, " +
            $"DestinationAssigned={destinationAssigned}, Remaining={agent.remainingDistance:F2}\n" +
            $"AgentVelocity={agent.velocity}, DesiredVelocity={agent.desiredVelocity}, " +
            $"Transform={transform.position}, NextPosition={agent.nextPosition}\n" +
            $"Animator={animationInfo}, Rigidbody={physicsInfo}\n" +
            $"UpdatePosition={agent.updatePosition}, ManualSync={wormManualPositionSync}, " +
            $"최근 루트 수평이동={movement:F2}, Agent 시뮬레이션 이동={simMovement:F2}\n" +
            $"최근 목적지 오류={lastFailureReason}", this);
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
        // MALLOX는 LateUpdate에서 한 번만 회전시켜 애니메이션과 덮어쓰기를 피합니다.
        if ((IsMallox || IsTrojan) && !latePass) return;
        Vector3 direction = (IsMallox || IsTrojan) ? agent.velocity : agent.desiredVelocity;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.01f && (IsMallox || IsTrojan))
        {
            direction = agent.desiredVelocity;
            direction.y = 0f;
        }
        if (direction.sqrMagnitude <= 0.01f) return;
        float yaw = IsMallox ? malloxYawOffset : (IsTrojan ? trojanYawOffset : rotationOffset);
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
        if (other.CompareTag("Goal")) OnReachGoal();
    }

    // MALLOX가 Stage 2의 큰 Goal Trigger를 소환 지점에서 밟는 경우
    // 실제로 마지막 지점에 도착하기 전에는 절대 공격/이동정지하지 않습니다.
    public void OnReachGoal()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (Time.time - spawnTime < 1f) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;

        if (isStage2Mallox)
        {
            bool passedFinalPoint = currentPath != null && currentPath.Length >= 2 &&
                                    currentIndex >= currentPath.Length - 1;
            bool nearFinalPoint = hasFinalWaypointDestination && agent != null &&
                agent.enabled && agent.isOnNavMesh &&
                HorizontalDistance(agent.nextPosition, finalWaypointDestination) <= Mathf.Max(1.25f, waypointReachDistance) &&
                Mathf.Abs(agent.nextPosition.y - finalWaypointDestination.y) <= DestinationHeightTolerance(Mathf.Max(2f, agent.height));

            if (!passedFinalPoint || !nearFinalPoint)
            {
                if (showDebugLog && Time.time >= nextStage2GoalWarningTime)
                {
                    nextStage2GoalWarningTime = Time.time + 3f;
                    Debug.LogWarning($"[Stage2 MALLOX] Goal 조기 접촉 무시: " +
                        $"Waypoint={currentIndex}/{(currentPath == null ? 0 : currentPath.Length)}, " +
                        $"마지막 목적지={finalWaypointDestination}, 현재={agent.nextPosition}", this);
                }
                // 마지막 지점을 지났다고 표시됐지만 도착하지 않았다면 되돌려 재탐색.
                if (currentPath != null && currentIndex >= currentPath.Length)
                {
                    currentIndex = currentPath.Length - 1;
                    destinationAssigned = false;
                    nextDestinationRetryTime = Time.time;
                }
                return;
            }
        }
        // Stage 3의 넓은 Goal 트리거가 스폰된 몬스터에 조기 접촉할 수 있음.
        // 실제 마지막 A/B 웨이포인트에 도착했을 때에만 공격으로 전환합니다.
        if (isStage3NormalMovement && stage3RequireFinalWaypointForGoal)
        {
            bool reachedLastIndex = currentPath != null && currentPath.Length >= 2 &&
                                    currentIndex >= currentPath.Length - 1;
            bool arrivedAtFinalPoint = hasFinalWaypointDestination && agent != null &&
                agent.enabled && agent.isOnNavMesh &&
                HorizontalDistance(agent.nextPosition, finalWaypointDestination) <=
                    Mathf.Max(waypointReachDistance, stage3GoalReachHorizontal) &&
                Mathf.Abs(agent.nextPosition.y - finalWaypointDestination.y) <=
                    DestinationHeightTolerance(Mathf.Max(0.1f, stage3GoalReachVertical));

            if (!reachedLastIndex || !arrivedAtFinalPoint)
            {
                if (showDebugLog && Time.time >= nextStage3GoalWarningTime)
                {
                    nextStage3GoalWarningTime = Time.time + 3f;
                    Debug.LogWarning($"[Stage3 A/B] Goal 조기 접촉 무시: " +
                        $"경로={(pathIndex == 0 ? "A" : "B")}, 현재포인트={currentIndex}/" +
                        $"{(currentPath != null ? currentPath.Length : 0)}, " +
                        $"마지막={finalWaypointDestination}, 현재={agent.nextPosition}", this);
                }
                // 마지막 포인트로 재이동해야 하는 경우 회복시킵니다.
                if (currentPath != null && currentIndex >= currentPath.Length)
                {
                    currentIndex = currentPath.Length - 1;
                    destinationAssigned = false;
                    nextDestinationRetryTime = Time.time;
                }
                return;
            }
        }

        StartCoroutine(AttackGoalRoutine());
    }

    private void ConfigureStage3PhysicsAndAnimation()
    {
        if (!isStage3NormalMovement || !stage3FixPhysicsAndRootMotion) return;

        // NavMeshAgent가 이동을 전담하도록 물리와 애니메이션의 위치 덮어쓰기를 방지.
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.constraints &= ~(RigidbodyConstraints.FreezePositionX |
                                  RigidbodyConstraints.FreezePositionY |
                                  RigidbodyConstraints.FreezePositionZ);
        }
        foreach (Animator animator in GetComponentsInChildren<Animator>(true))
        {
            if (animator != null)
                animator.applyRootMotion = false;
        }
    }

    private void DiagnoseStage3Movement()
    {
        if (!isStage3NormalMovement || !showDebugLog || agent == null ||
            !agent.enabled || !agent.isOnNavMesh || isAttacking || hasFinished)
            return;
        if (Time.time < nextStage3DiagnosticTime) return;
        nextStage3DiagnosticTime = Time.time + 3f;

        float rootMove = HorizontalDistance(transform.position, lastStage3DiagnosticRoot);
        float agentMove = HorizontalDistance(agent.nextPosition, lastStage3DiagnosticAgent);
        lastStage3DiagnosticRoot = transform.position;
        lastStage3DiagnosticAgent = agent.nextPosition;
        if (rootMove > 0.2f && agentMove > 0.2f) return;

        Rigidbody body = GetComponent<Rigidbody>();
        string rbInfo = body != null
            ? $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, Constraints={body.constraints}"
            : "없음";
        Debug.LogWarning($"[Stage3 A/B 정지 진단] ID={(enemyStats != null ? enemyStats.enemyID : -1)} " +
            $"경로={(pathIndex == 0 ? "A" : "B")}, " +
            $"Waypoint={currentIndex}/{(currentPath != null ? currentPath.Length : 0)}, " +
            $"AgentSpeed={agent.speed:F2}, Stun={(enemyStats != null && enemyStats.isStunned)}, " +
            $"BaseOffset={agent.baseOffset}, 목적지={currentDestination}, " +
            $"목적지지정={destinationAssigned}, Pending={agent.pathPending}, " +
            $"NavMesh={agent.isOnNavMesh}, Stopped={agent.isStopped}, " +
            $"HasPath={agent.hasPath}, PathStatus={agent.pathStatus}, " +
            $"Remaining={agent.remainingDistance:F2}, " +
            $"RootMove={rootMove:F2}, AgentMove={agentMove:F2}, " +
            $"루트={transform.position}, Agent위치={agent.nextPosition}, " +
            $"수동동기화={stage3ManualPositionSync}, Rigidbody={rbInfo}, " +
            $"목적지실패={lastFailureReason}", this);
    }

    private void ConfigureStage2MalloxPhysicsAndAnimation()
    {
        if (isStage2Mallox) ConfigureMalloxPhysicsAndAnimation();
    }

    private void ConfigureMalloxPhysicsAndAnimation()
    {
        if (!IsMallox) return;
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.constraints &= ~(RigidbodyConstraints.FreezePositionX |
                                  RigidbodyConstraints.FreezePositionY |
                                  RigidbodyConstraints.FreezePositionZ);
        }
        foreach (Animator animator in GetComponentsInChildren<Animator>(true))
            if (animator != null) animator.applyRootMotion = false;
    }

    private void DiagnoseStage2Mallox()
    {
        if (!isStage2Mallox || !showDebugLog || agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        if (Time.time < nextStage2DiagnosticTime) return;
        nextStage2DiagnosticTime = Time.time + 3f;
        float moved = HorizontalDistance(transform.position, lastStage2DiagnosticPosition);
        float navMoved = HorizontalDistance(agent.nextPosition, lastStage2DiagnosticNavPosition);
        lastStage2DiagnosticPosition = transform.position;
        lastStage2DiagnosticNavPosition = agent.nextPosition;
        // Agent만 움직이고 루트가 멈춘 경우도 출력합니다 (기존 코드는 이 경우 로그를 생략).
        if (moved >= 0.2f && navMoved >= 0.2f) return;

        Rigidbody body = GetComponent<Rigidbody>();
        string rigidbodyInfo = body == null ? "없음" :
            $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, Constraints={body.constraints}";
        Debug.LogWarning($"[Stage2 MALLOX 정지 진단] {name} ID={enemyStats.enemyID}, " +
            $"Waypoint={currentIndex}/{(currentPath == null ? 0 : currentPath.Length)}, " +
            $"스턴={enemyStats.isStunned}, Enemy속도={enemyStats.GetCurrentSpeed():F2}, " +
            $"AgentSpeed={agent.speed:F2}, Stopped={agent.isStopped}, " +
            $"NavMesh={agent.isOnNavMesh}, HasPath={agent.hasPath}, Pending={agent.pathPending}, " +
            $"PathStatus={agent.pathStatus}, Remaining={agent.remainingDistance:F2}, " +
            $"Vel={agent.velocity}, Desired={agent.desiredVelocity}, " +
            $"Transform={transform.position}, AgentPos={agent.nextPosition}, " +
            $"RootMove={moved:F2}, AgentMove={navMoved:F2}, ManualSync={stage2MalloxManualPositionSync}, " +
            $"Rigidbody={rigidbodyInfo}, 이전목적지실패={lastFailureReason}", this);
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
        if (showDebugLog) Debug.Log($"[MonsterMovement] 중앙 타워 공격: {name}", this);

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration));
        if (enemyStats != null && enemyStats.IsDeadCheck()) yield break;
        hasFinished = true;
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
        Destroy(gameObject);
    }
}
