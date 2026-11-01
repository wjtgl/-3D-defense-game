using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정 (노선 분리용)")]
    public int pathIndex = 0;

    private NavMeshAgent agent;
    private Enemy enemyStats;
    private bool hasFinished = false;
    private float spawnTime;

    private Transform[] currentPath;
    private int currentIndex = 0;

    private bool isDashing = false;
    private float dashMultiplier = 1.0f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyStats = GetComponent<Enemy>();
        if (agent != null)
        {
            agent.updateUpAxis = false;
            agent.updateRotation = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.enabled = false;
            agent.updatePosition = true;
        }
    }

    void Start()
    {
        spawnTime = Time.time;
        StartCoroutine(InitAndMoveRoutine());
    }

    IEnumerator InitAndMoveRoutine()
    {
        // ★ [스테이지 통합 경로 할당 시스템]: 스테이지 1, 2 웨이포인트 자동 감지 (Stage 3 제거 완료)
        currentPath = GetCurrentPath();

        if (currentPath == null || currentPath.Length == 0)
        {
            Debug.LogError($"<color=red><b>[MonsterMovement 에러]</b></color> 몬스터의 이동 경로(currentPath)가 비어있습니다! pathIndex: {pathIndex}");
            yield break;
        }

        Vector3 spawnPos = currentPath[0].position;
        transform.position = new Vector3(spawnPos.x, transform.position.y, spawnPos.z);

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
        }

        agent.enabled = true;
        yield return new WaitForEndOfFrame();

        if (agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
        }

        currentIndex = 1;
        MoveToNextWaypoint();
    }

    /// <summary>
    /// 현재 활성화된 스테이지 매니저를 감지하여 알맞은 노선 배열을 반환합니다.
    /// </summary>
    Transform[] GetCurrentPath()
    {
        // 1. 스테이지 2인 경우 (4개 노선)
        if (Waypoints_Stage2.Instance != null)
        {
            switch (pathIndex)
            {
                case 0: return Waypoints_Stage2.path1Points;
                case 1: return Waypoints_Stage2.path2Points;
                case 2: return Waypoints_Stage2.path3Points;
                case 3: return Waypoints_Stage2.path4Points;
                default: return Waypoints_Stage2.path1Points;
            }
        }
        // 2. 스테이지 1인 경우 (기본 Waypoints)
        else
        {
            return (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        }
    }

    void MoveToNextWaypoint()
    {
        if (currentPath == null || currentIndex >= currentPath.Length) return;

        if (currentPath[currentIndex] != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(currentPath[currentIndex].position);
        }
    }

    void Update()
    {
        if (hasFinished || agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        float baseSpeed = enemyStats != null ? enemyStats.GetCurrentSpeed() : 3.5f;
        agent.speed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;

        if (!agent.pathPending && agent.remainingDistance <= 0.5f)
        {
            currentIndex++;
            if (currentPath != null && currentIndex < currentPath.Length)
            {
                MoveToNextWaypoint();
            }
            else
            {
                OnReachGoal();
            }
        }

        if (agent.hasPath)
        {
            Vector3 vel = agent.desiredVelocity;
            if (vel.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z)),
                    Time.deltaTime * 12f);
        }
    }

    public void TriggerDash(float multiplier, float duration)
    {
        if (isDashing) return;
        StartCoroutine(DashRoutine(multiplier, duration));
    }

    IEnumerator DashRoutine(float multiplier, float duration)
    {
        isDashing = true;
        dashMultiplier = multiplier;
        yield return new WaitForSeconds(duration);
        isDashing = false;
        dashMultiplier = 1.0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal")) OnReachGoal();
    }

    public void OnReachGoal()
    {
        if (Time.time - spawnTime < 1.0f) return;
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (hasFinished) return;

        hasFinished = true;
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats?.baseDamage ?? 10);

        Destroy(gameObject);
    }
}