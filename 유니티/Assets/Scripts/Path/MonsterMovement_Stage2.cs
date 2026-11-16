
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

    private NavMeshAgent agent;
    private Enemy enemyStats;

    private Transform[] currentPath;
    private int currentIndex;

    private bool hasFinished;
    private bool isDashing;
    private bool destinationAssigned;

    private float dashMultiplier = 1f;
    private float spawnTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();

        agent.enabled = false;

        // 3D NavMesh 기준
        agent.updateUpAxis = true;
        agent.updateRotation = false;
        agent.updatePosition = true;

        agent.obstacleAvoidanceType =
            ObstacleAvoidanceType.NoObstacleAvoidance;

        agent.autoRepath = true;
        agent.autoBraking = true;
        agent.stoppingDistance = 0.1f;
    }

    private void Start()
    {
        spawnTime = Time.time;
        StartCoroutine(InitializeMovement());
    }

    private IEnumerator InitializeMovement()
    {
        // SpawnEnemy에서 pathIndex 설정 완료 대기
        yield return null;

        currentPath = pathIndex == 0
            ? Waypoints_Stage2.path1Points
            : Waypoints_Stage2.path2Points;

        if (currentPath == null ||
            currentPath.Length < 2)
        {
            Debug.LogError(
                $"[Stage2] 이동 경로가 없습니다. " +
                $"pathIndex: {pathIndex}",
                this
            );
            yield break;
        }

        // 실제 소환 위치를 기준으로 NavMesh 검색
        Vector3 startPosition = transform.position;

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(
            startPosition,
            out hit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                $"[Stage2] NavMesh를 찾을 수 없습니다.\n" +
                $"몬스터: {name}\n" +
                $"위치: {startPosition}",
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
                $"[Stage2] NavMeshAgent 연결 실패: {name}",
                this
            );

            agent.enabled = false;
            yield break;
        }

        agent.isStopped = false;
        agent.ResetPath();

        // 현재 스폰 위치에서 첫 번째 이동 지점으로 출발
        currentIndex = 1;
        MoveToNextWaypoint();

        Debug.Log(
            $"[Stage2] 이동 시작 / " +
            $"몬스터: {name} / " +
            $"경로: {pathIndex}",
            this
        );
    }

    private void MoveToNextWaypoint()
    {
        destinationAssigned = false;

        if (currentPath == null ||
            currentIndex >= currentPath.Length)
        {
            return;
        }

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
        {
            return;
        }

        Transform target = currentPath[currentIndex];

        if (target == null)
        {
            Debug.LogError(
                $"[Stage2] Waypoint {currentIndex}가 없습니다.",
                this
            );
            return;
        }

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(
            target.position,
            out hit,
            navMeshSearchRadius,
            agent.areaMask))
        {
            Debug.LogError(
                $"[Stage2] 목적지 NavMesh 탐색 실패!\n" +
                $"몬스터: {name}\n" +
                $"Waypoint: {currentIndex}\n" +
                $"위치: {target.position}",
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
                $"[Stage2] 목적지 설정 실패: " +
                $"{name} / Waypoint {currentIndex}",
                this
            );
        }
    }

    private void Update()
    {
        if (hasFinished ||
            agent == null ||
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

        if (agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            Debug.LogWarning(
                $"[Stage2] 경로가 유효하지 않습니다: {name}",
                this
            );

            destinationAssigned = false;
            return;
        }

        if (agent.pathStatus == NavMeshPathStatus.PathPartial)
        {
            Debug.LogWarning(
                $"[Stage2] 목적지까지 연결되지 않은 경로: {name}",
                this
            );

            destinationAssigned = false;
            agent.ResetPath();
            return;
        }

        if (!float.IsInfinity(agent.remainingDistance) &&
            agent.remainingDistance <=
                Mathf.Max(
                    waypointReachDistance,
                    agent.stoppingDistance))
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
        if (isDashing || hasFinished)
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
        {
            OnReachGoal();
        }
    }

    public void OnReachGoal()
    {
        if (hasFinished)
            return;

        if (Time.time - spawnTime < 1f)
            return;

        if (enemyStats != null &&
            enemyStats.IsDeadCheck())
            return;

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
