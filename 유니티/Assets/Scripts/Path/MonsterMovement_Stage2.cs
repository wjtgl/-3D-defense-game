
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement_Stage2 : MonoBehaviour
{
    [Header("스테이지 2 경로")]
    public int pathIndex = 0;

    [Header("이동 설정")]
    public float waypointReachDistance = 0.5f;
    public float navMeshSearchRadius = 5f;
    public float rotationSpeed = 12f;
    public float rotationOffset = -90f;

    [Header("중앙 타워 공격")]
    public float attackDuration = 1.5f;

    [Header("디버그")]
    public bool showDebugLog = true;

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
        agent.updateUpAxis = true;
        agent.updateRotation = false;
        agent.updatePosition = true;

        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.1f;

        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    private void Start()
    {
        spawnTime = Time.time;
        StartCoroutine(InitializeMovement());
    }

    private IEnumerator InitializeMovement()
    {
        yield return null;

        currentPath = pathIndex == 0
            ? Waypoints_Stage2.path1Points
            : Waypoints_Stage2.path2Points;

        if (currentPath == null ||
            currentPath.Length < 2)
        {
            Debug.LogError(
                $"[Stage2] 이동 경로 부족: {name}",
                this
            );
            yield break;
        }

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(
            transform.position,
            out hit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                $"[Stage2] NavMesh 탐색 실패: {name}",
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
                $"[Stage2] Agent 연결 실패: {name}",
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

    private void MoveToNextWaypoint()
    {
        destinationAssigned = false;

        if (currentPath == null ||
            currentIndex >= currentPath.Length)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        Transform waypoint = currentPath[currentIndex];

        if (waypoint == null)
        {
            Debug.LogError(
                $"[Stage2] Waypoint 없음: {currentIndex}",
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
                $"[Stage2] 목적지 NavMesh 탐색 실패: " +
                $"{name} / {currentIndex}",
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
                $"[Stage2] 목적지 설정 실패: {name}",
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
            return;

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        ApplyMonsterSpeed();

        if (!destinationAssigned)
            return;

        if (agent.pathPending)
            return;

        if (agent.pathStatus !=
            NavMeshPathStatus.PathComplete)
        {
            return;
        }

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
                MoveToNextWaypoint();
            else
                OnReachGoal();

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
        if (isDashing || hasFinished || isAttacking)
            return;

        StartCoroutine(DashRoutine(multiplier, duration));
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
            OnReachGoal();
    }

    public void OnReachGoal()
    {
        if (hasFinished || isAttacking)
            return;

        if (Time.time - spawnTime < 1f)
            return;

        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
            return;

        StartCoroutine(AttackGoalRoutine());
    }

    private IEnumerator AttackGoalRoutine()
    {
        isAttacking = true;
        destinationAssigned = false;

        // 몬스터 이동 중단
        if (agent != null &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        // 중앙 타워 공격 애니메이션
        if (enemyAnimation != null)
            enemyAnimation.PlayAttack();

        if (showDebugLog)
        {
            Debug.Log(
                $"[Stage2] 공격 시작: {name}",
                this
            );
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration)
        );

        // 공격 중 사망했으면 기지 피해 취소
        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
            yield break;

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
