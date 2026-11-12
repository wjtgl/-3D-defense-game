using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정 (스테이지별 노선 분리용)")]
    public int pathIndex = 0; // 스테이지 1 (0, 1) / 스테이지 2 (0~3)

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
        currentPath = GetCurrentPath();

        if (currentPath == null || currentPath.Length == 0)
        {
            Debug.LogError($"<color=red><b>[MonsterMovement 에러]</b></color> 몬스터의 이동 경로(currentPath)가 비어있습니다! pathIndex: {pathIndex}");
            yield break;
        }

        Vector3 spawnPos = currentPath[0].position;

        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
        {
            transform.position = hit.position;
        }
        else
        {
            transform.position = spawnPos;
        }

        agent.enabled = true;
        yield return new WaitForEndOfFrame();

        if (agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
        }

        yield return null;

        ApplyMonsterSpeed();

        currentIndex = 1;
        MoveToNextWaypoint();
    }

    Transform[] GetCurrentPath()
    {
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
        else
        {
            return (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        }
    }

    void ApplyMonsterSpeed()
    {
        if (agent == null) return;

        float baseSpeed = 3.5f;
        if (enemyStats != null)
        {
            baseSpeed = enemyStats.GetCurrentSpeed();
        }

        // ★ [수정 완료]: 깨져 있던 곱하기 연산 정상 복구
        agent.speed = isDashing ? (baseSpeed * dashMultiplier) : baseSpeed;
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;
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

        ApplyMonsterSpeed();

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
            {
                // ★ [회전 보정 추가]: 모델이 옆으로 눕는 현상을 잡기 위해 이동 방향에 -90도 오프셋 반영
                Quaternion targetRot = Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z));
                targetRot *= Quaternion.Euler(0, -90f, 0);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRot,
                    Time.deltaTime * 12f);
            }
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