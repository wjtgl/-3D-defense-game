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

    [Header("회전")]
    public float rotationSpeed = 12f;
    public float rotationOffset = -90f;

    [Header("중앙 타워 공격")]
    [Min(0f)] public float attackDuration = 1.5f;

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

    // Waypoints_Stage2의 탐색 허용치와 이동 목적지 탐색 허용치를 일치시킨다.
    // 소환된 인스턴스에만 적용되며 프리팹 에셋은 변경하지 않는다.
    public void ConfigureWaypointSearch(float horizontalTolerance, float verticalTolerance, float probeStep)
    {
        waypointHorizontalTolerance = Mathf.Max(0.05f, horizontalTolerance);
        waypointVerticalTolerance = Mathf.Max(0f, verticalTolerance);
        waypointHeightProbeStep = Mathf.Max(0.1f, probeStep);
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        enemyAnimation = GetComponent<EnemyAnimation>();

        if (GetComponent<MonsterMovement>() != null)
        {
            initializationFailed = true;
            Debug.LogError($"[Stage2 Move] {name}: MonsterMovement와 중복 부착. 프리팹에서 일반 이동 스크립트를 제거하세요.", this);
            enabled = false;
            return;
        }

        agent.enabled = false;
        agent.updateRotation = false;
        agent.updateUpAxis = true;
        agent.updatePosition = true;
        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.1f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    private void Start()
    {
        if (initializationFailed) return;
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

        Vector3 requestedSpawn = transform.position;
        if (!TrySampleSpawn(requestedSpawn, out Vector3 validSpawn))
        {
            Debug.LogError($"[Stage2 Move] 스폰 NavMesh 실패: {name}, 위치={requestedSpawn}, AgentType={agent.agentTypeID}", this);
            yield break;
        }

        transform.position = validSpawn;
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

        currentIndex = 0;
        if (TryFindWaypointDestination(currentPath[0].position, out Vector3 firstDestination))
        {
            float horizontal = HorizontalDistance(validSpawn, firstDestination);
            float vertical = Mathf.Abs(validSpawn.y - firstDestination.y);
            if (horizontal <= firstWaypointSkipDistance && vertical <= maxHeightDifference)
                currentIndex = 1;
        }

        if (showDebugLog)
            Debug.Log($"[Stage2 Move] 초기화: {name}, 경로={(pathIndex == 0 ? "A" : "B")}, " +
                      $"스폰={validSpawn}, 다음 Waypoint[{currentIndex}], CSV속도={agent.speed}", this);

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

        float score = HorizontalDistance(requested, hit.position) +
                      Mathf.Abs(requested.y - hit.position.y) * 0.05f;
        if (score >= bestDistance) return;

        bestDistance = score;
        bestResult = hit.position;
        found = true;
    }

    private void SetNextDestination()
    {
        destinationAssigned = false;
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
            // 영구 정지 대신 주기적으로 재검사. 잘못 Bake된 경로는 자동으로 고쳐지지 않는다.
            nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
            if (Time.time - lastDestinationWarningTime >= 5f)
            {
                lastDestinationWarningTime = Time.time;
                Debug.LogError($"[Stage2 Move] {name}: Waypoint[{currentIndex}] 목적지 탐색 실패. " +
                    $"원본={waypoint.position}, Agent위치={agent.nextPosition}, " +
                    $"수평허용={waypointHorizontalTolerance}, 높이허용={waypointVerticalTolerance}, " +
                    $"AgentType={agent.agentTypeID}. 경로 연결 및 NavMesh 높이를 확인하세요.", this);
            }
            return;
        }

        agent.isStopped = false;
        destinationAssigned = agent.SetDestination(destination);
        if (!destinationAssigned)
        {
            Debug.LogError($"[Stage2 Move] {name}: SetDestination 실패, 목적지={destination}", this);
        }
        else if (showDebugLog)
        {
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
        if (!destinationAssigned)
        {
            if (Time.time >= nextDestinationRetryTime)
                SetNextDestination();
            return;
        }
        if (agent.pathPending) return;

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError($"[Stage2 Move] {name}: 이동 경로 오류={agent.pathStatus}, Waypoint[{currentIndex}]", this);
            destinationAssigned = false;
            agent.ResetPath();
            nextDestinationRetryTime = Time.time + Mathf.Max(0.1f, destinationRetryInterval);
            return;
        }

        float reachDistance = Mathf.Max(waypointReachDistance, agent.stoppingDistance);
        if (!float.IsInfinity(agent.remainingDistance) &&
            !float.IsNaN(agent.remainingDistance) &&
            agent.remainingDistance <= reachDistance &&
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

    private void ApplyMonsterSpeed()
    {
        float baseSpeed = enemyStats != null ? enemyStats.GetCurrentSpeed() : 3.5f;
        agent.speed = Mathf.Max(0f, (isDashing ? baseSpeed * dashMultiplier : baseSpeed) * CheatManager.MonsterSpeedMultiplier);
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;
    }

    private void UpdateMonsterRotation()
    {
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.01f) return;
        Quaternion target = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, rotationOffset, 0f);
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

    public void OnReachGoal()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (Time.time - spawnTime < 1f) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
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
