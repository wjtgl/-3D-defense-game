using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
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
    private bool hasFinished;
    private bool isAttacking;
    private bool isDashing;
    private bool destinationAssigned;
    private bool initializationFailed;
    private float dashMultiplier = 1f;
    private float spawnTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        enemyAnimation = GetComponent<EnemyAnimation>();

        if (GetComponent<MonsterMovement_Stage2>() != null)
        {
            initializationFailed = true;
            Debug.LogError($"[MonsterMovement] {name}: 이동 스크립트 중복. 프리팹에서 하나만 남겨주세요.", this);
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
        yield return null; // Waypoints가 pathIndex 설정하도록 한 프레임 대기
        if (!isActiveAndEnabled || initializationFailed) yield break;

        if (pathIndex != 0 && pathIndex != 1)
        {
            Debug.LogError($"[MonsterMovement] {name}: pathIndex {pathIndex} 오류 (0=A, 1=B).", this);
            yield break;
        }

        // 스테이지 2 MALLOX(20051) 예외: 일반 이동 엔진을 쓰면서
        // 실제 경로는 Waypoints_Stage2의 A/B 포인트를 사용한다.
        // 다른 몬스터 및 스테이지 1/3은 기존 Waypoints 경로를 유지.
        bool useStage2BossPath = enemyStats != null && enemyStats.enemyID == 20051 &&
            (gameObject.scene.name.Contains("Stage 2") || gameObject.scene.name.Contains("Stage2"));

        if (useStage2BossPath)
            currentPath = pathIndex == 0 ? Waypoints_Stage2.path1Points : Waypoints_Stage2.path2Points;
        else
            currentPath = pathIndex == 0 ? Waypoints.path1Points : Waypoints.path2Points;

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

        agent.isStopped = false;
        agent.ResetPath();
        ApplyMonsterSpeed();

        // 첫 포인트에 이미 도착해 있다면 두 번째 포인트부터 이동
        currentIndex = 0;
        if (currentPath[0] != null)
        {
            Vector3 first = currentPath[0].position;
            float flatDistance = Vector2.Distance(
                new Vector2(validSpawn.x, validSpawn.z),
                new Vector2(first.x, first.z));
            if (flatDistance <= firstWaypointSkipDistance)
                currentIndex = 1;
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
        if (!NavMesh.SamplePosition(request, out NavMeshHit hit, navMeshSearchRadius, GetFilter()))
            return false;
        if (Mathf.Abs(request.y - hit.position.y) > maxHeightDifference)
            return false;
        result = hit.position;
        return true;
    }

    // 웨이포인트는 공중에 있는 빈 Transform일 수 있음.
    // 원래 Y뿐 아니라 몬스터가 서 있는 높이를 기준으로 위/아래 후보를 검색.
    // 수평 오차, 수직 오차, 실제 경로 연결성을 모두 검사함.
    private bool TryFindWaypointDestination(Vector3 request, out Vector3 result, out string reason)
    {
        result = request;
        reason = "근처에서 연결 가능한 NavMesh를 찾지 못했습니다";
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            reason = "Agent가 NavMesh에 연결되어 있지 않습니다";
            return false;
        }

        float agentY = agent.nextPosition.y;
        float[] searchYs =
        {
            request.y,
            agentY,
            request.y + 0.75f,
            request.y - 0.75f,
            request.y + 1.5f,
            request.y - 1.5f,
            request.y + 3f,
            request.y - 3f
        };

        NavMeshQueryFilter filter = GetFilter();
        float bestScore = float.PositiveInfinity;
        bool foundAnySurface = false;
        bool foundConnected = false;

        foreach (float searchY in searchYs)
        {
            Vector3 probe = new Vector3(request.x, searchY, request.z);
            // 작은 샘플 반경만 사용: 다른 길로 잘못 스냅하는 것 방지
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit,
                    Mathf.Max(0.1f, waypointHorizontalTolerance), filter))
                continue;

            foundAnySurface = true;
            Vector3 candidate = hit.position;
            float horizontal = Vector2.Distance(
                new Vector2(candidate.x, candidate.z),
                new Vector2(request.x, request.z));
            float vertical = Mathf.Abs(candidate.y - request.y);
            if (horizontal > waypointHorizontalTolerance || vertical > waypointVerticalTolerance)
                continue;

            NavMeshPath checkPath = new NavMeshPath();
            if (!agent.CalculatePath(candidate, checkPath) ||
                checkPath.status != NavMeshPathStatus.PathComplete)
                continue;

            foundConnected = true;
            // 원본 웨이포인트에 최대한 가까운, 연결된 위치 선택
            float score = horizontal * 4f + vertical;
            if (score < bestScore)
            {
                bestScore = score;
                result = candidate;
            }
        }

        if (foundConnected) return true;
        reason = !foundAnySurface
            ? "후보 높이에서 NavMesh 표면이 발견되지 않음"
            : "NavMesh가 있더라도 높이/수평 허용치를 넘거나 현재 위치에서 경로가 끊겨 있음";
        return false;
    }

    private void SetNextDestination()
    {
        destinationAssigned = false;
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
            Debug.LogError(
                $"[MonsterMovement] {name}: Waypoint[{currentIndex}] 목적지 탐색 실패\n" +
                $"Waypoint={waypoint.position}, Agent위치={agent.nextPosition}\n" +
                $"수평허용={waypointHorizontalTolerance}, 수직허용={waypointVerticalTolerance}\n" +
                $"원인={reason}", this);
            return;
        }

        agent.isStopped = false;
        destinationAssigned = agent.SetDestination(destination);
        if (!destinationAssigned)
            Debug.LogError($"[MonsterMovement] {name}: SetDestination 실패. 목적지={destination}", this);
        else if (showDebugLog)
            Debug.Log($"[MonsterMovement] {name}: Waypoint[{currentIndex}] 원본={waypoint.position} → NavMesh={destination}", this);
    }

    private void Update()
    {
        if (initializationFailed || hasFinished || isAttacking) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        ApplyMonsterSpeed();
        if (!destinationAssigned || agent.pathPending) return;

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError($"[MonsterMovement] {name}: 이동 중 경로 이상 ({agent.pathStatus}), Waypoint={currentIndex}", this);
            destinationAssigned = false;
            agent.ResetPath();
            return;
        }

        float reach = Mathf.Max(waypointReachDistance, agent.stoppingDistance);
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
        if (showDebugLog) Debug.Log($"[MonsterMovement] 중앙 타워 공격: {name}", this);

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration));
        if (enemyStats != null && enemyStats.IsDeadCheck()) yield break;
        hasFinished = true;
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
        Destroy(gameObject);
    }
}
