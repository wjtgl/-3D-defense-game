using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement_Stage2 : MonoBehaviour
{
    [Header("경로 설정 (4개 노선 분리용)")]
    public int pathIndex = 0; // 0: LeftA, 1: RightA, 2: LeftB, 3: RightB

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
        switch (pathIndex)
        {
            case 0: currentPath = Waypoints_Stage2.path1Points; break;
            case 1: currentPath = Waypoints_Stage2.path2Points; break;
            case 2: currentPath = Waypoints_Stage2.path3Points; break;
            case 3: currentPath = Waypoints_Stage2.path4Points; break;
            default: currentPath = Waypoints_Stage2.path1Points; break;
        }

        if (currentPath == null || currentPath.Length == 0) yield break;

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

        currentIndex = 1;
        MoveToNextWaypoint();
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

        // ★ [수정 완료]: 깨져 있던 곱하기 연산 정상 복구
        agent.speed = isDashing ? (baseSpeed * dashMultiplier) : baseSpeed;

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