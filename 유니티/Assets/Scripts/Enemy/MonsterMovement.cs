using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정")]
    public int pathIndex = 0;

    [Header("이동 설정")]
    public float waypointReachDistance = 0.5f;
    public float navMeshSearchRadius = 5f;
    public float rotationSpeed = 12f;
    public float rotationOffset = -90f;

    [Header("중앙 타워 공격")]
    public float attackDuration = 1.5f;

    [Header("디버그")]
    public bool showDebugLog = false;

    private NavMeshAgent agent;
    private Enemy enemyStats;
    private EnemyAnimation enemyAnimation;

    private Transform[] currentPath;
    private int currentIndex;

    private bool hasFinished = false;
    private bool isAttacking = false;
    private bool isDashing = false;
    private bool destinationAssigned = false;

    private float dashMultiplier = 1f;
    private float spawnTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        enemyAnimation = GetComponent<EnemyAnimation>();

        agent.enabled = false;
        agent.updateRotation = false;
        agent.updateUpAxis = true;
        agent.updatePosition = true;
        agent.autoRepath = true;

        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.NoObstacleAvoidance;

        agent.stoppingDistance = 0.1f;
    }

    private void Start()
    {
        spawnTime = Time.time;

        StartCoroutine(InitAndMoveRoutine());
    }

    private IEnumerator InitAndMoveRoutine()
    {
        // 스폰 시 전달된 pathIndex 반영
        yield return null;

        currentPath = GetCurrentPath();

        if (currentPath == null ||
            currentPath.Length < 2)
        {
            Debug.LogError(
                $"[MonsterMovement] 경로 부족: {name}",
                this
            );
            yield break;
        }

        Vector3 spawnPos = transform.position;

        NavMeshHit hit;

        // 소환 위치가 NavMesh에 있는지 검사
        if (!NavMesh.SamplePosition(
            spawnPos,
            out hit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                $"[MonsterMovement] NavMesh 탐색 실패\n" +
                $"몬스터: {name}\n" +
                $"위치: {spawnPos}",
                this
            );
            yield break;
        }

        transform.position = hit.position;

        agent.enabled = true;

        yield return null;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                $"[MonsterMovement] Agent 연결 실패: {name}",
                this
            );

            agent.enabled = false;
            yield break;
        }

        agent.isStopped = false;
        agent.ResetPath();

        ApplyMonsterSpeed();

        currentIndex = 1;
        MoveToNextWaypoint();
    }

    private Transform[] GetCurrentPath()
    {
        if (Waypoints_Stage2.Instance != null &&
            Waypoints_Stage2.Instance.isActiveAndEnabled)
        {
            return pathIndex == 0
                ? Waypoints_Stage2.path1Points
                : Waypoints_Stage2.path2Points;
        }

        return pathIndex == 0
            ? Waypoints.path1Points
            : Waypoints.path2Points;
    }

    private void MoveToNextWaypoint()
    {
        destinationAssigned = false;

        if (currentPath == null ||
            currentIndex >= currentPath.Length)
        {
            return;
        }

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        Transform waypoint = currentPath[currentIndex];

        if (waypoint == null)
        {
            Debug.LogError(
                $"[MonsterMovement] Waypoint 없음: {currentIndex}",
                this
            );
            return;
        }

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(
            waypoint.position,
            out hit,
            navMeshSearchRadius,
            agent.areaMask))
        {
            Debug.LogError(
                $"[MonsterMovement] 목적지 NavMesh 없음\n" +
                $"몬스터: {name}\n" +
                $"Waypoint: {currentIndex}",
                this
            );
            return;
        }

        agent.isStopped = false;

        destinationAssigned =
            agent.SetDestination(hit.position);

        if (!destinationAssigned)
        {
            Debug.LogError(
                $"[MonsterMovement] 경로 지정 실패: {name}",
                this
            );
        }
        else if (showDebugLog)
        {
            Debug.Log(
                $"[MonsterMovement] 이동 목적지: " +
                $"{hit.position}",
                this
            );
        }
    }

    private void Update()
    {
        if (hasFinished || isAttacking)
            return;

        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
        {
            return;
        }

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
        {
            return;
        }

        ApplyMonsterSpeed();

        if (!destinationAssigned)
            return;

        if (agent.pathPending)
            return;

        // NavMesh 경로가 유효하지 않으면 중지
        if (agent.pathStatus ==
            NavMeshPathStatus.PathInvalid)
        {
            Debug.LogWarning(
                $"[MonsterMovement] 잘못된 경로: {name}",
                this
            );

            destinationAssigned = false;
            return;
        }

        if (agent.pathStatus ==
            NavMeshPathStatus.PathPartial)
        {
            Debug.LogWarning(
                $"[MonsterMovement] 연결되지 않은 경로: {name}",
                this
            );

            destinationAssigned = false;
            agent.ResetPath();
            return;
        }

        // 목적지 도착 확인
        if (!float.IsInfinity(agent.remainingDistance) &&
            !float.IsNaN(agent.remainingDistance) &&
            agent.remainingDistance <=
            Mathf.Max(
                waypointReachDistance,
                agent.stoppingDistance) &&
            (!agent.hasPath ||
             agent.velocity.sqrMagnitude < 0.01f ||
             agent.remainingDistance <=
                 agent.stoppingDistance + 0.05f))
        {
            currentIndex++;

            if (currentIndex < currentPath.Length)
            {
                MoveToNextWaypoint();
            }
            else
            {
                OnReachGoal();
            }

            return;
        }

        UpdateMonsterRotation();
    }

    private void ApplyMonsterSpeed()
    {
        float baseSpeed = enemyStats != null
            ? enemyStats.GetCurrentSpeed()
            : 3.5f;

        agent.speed = Mathf.Max(
            0f,
            isDashing
                ? baseSpeed * dashMultiplier
                : baseSpeed
        );

        agent.acceleration = 50f;
        agent.angularSpeed = 360f;
    }

    private void UpdateMonsterRotation()
    {
        Vector3 velocity = agent.desiredVelocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude <= 0.01f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(velocity) *
            Quaternion.Euler(0f, rotationOffset, 0f);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

    public void TriggerDash(
        float multiplier,
        float duration)
    {
        if (isDashing ||
            hasFinished ||
            isAttacking)
        {
            return;
        }

        StartCoroutine(
            DashRoutine(multiplier, duration)
        );
    }

    private IEnumerator DashRoutine(
        float multiplier,
        float duration)
    {
        isDashing = true;
        dashMultiplier = multiplier;

        yield return new WaitForSeconds(duration);

        dashMultiplier = 1f;
        isDashing = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal"))
        {
            OnReachGoal();
        }
    }

    public void OnReachGoal()
    {
        if (hasFinished || isAttacking)
            return;

        if (Time.time - spawnTime < 1f)
            return;

        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
        {
            return;
        }

        StartCoroutine(AttackGoalRoutine());
    }

    private IEnumerator AttackGoalRoutine()
    {
        isAttacking = true;
        destinationAssigned = false;

        if (agent != null &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        // 공격 애니메이션 실행
        if (enemyAnimation != null)
        {
            enemyAnimation.PlayAttack();
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[MonsterMovement] 중앙 타워 공격: {name}",
                this
            );
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration)
        );

        // 공격 중 사망하면 기지 데미지 취소
        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
        {
            yield break;
        }

        hasFinished = true;

        if (GameManager.instance != null &&
            !GameManager.instance.isGameOver)
        {
            int damage = enemyStats != null
                ? enemyStats.baseDamage
                : 10;

            GameManager.instance.TakeBaseDamage(damage);
        }

        Destroy(gameObject);
    }
}
