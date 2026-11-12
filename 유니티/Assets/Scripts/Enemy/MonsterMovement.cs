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
        // 현재 활성화된 씬/스테이지에 맞는 경로 자동 할당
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

        // CSV 스펙 초기화 타이밍 보정
        yield return null;

        // 초기 속도 적용
        ApplyMonsterSpeed();

        currentIndex = 1;
        MoveToNextWaypoint();
    }

    /// <summary>
    /// 스테이지 매니저 존재 여부에 따라 알맞은 경로 배열을 반환합니다.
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

    /// <summary>
    /// CSV 스펙(Enemy)을 참조하여 기본 속도 및 대시 배율을 안전하게 반영합니다.
    /// </summary>
    void ApplyMonsterSpeed()
    {
        if (agent == null) return;

        float baseSpeed = 3.5f;
        if (enemyStats != null)
        {
            baseSpeed = enemyStats.GetCurrentSpeed();
        }

        // ★ [오타/연산자 누락 완전 해결]: 정상적인 곱하기 연산 적용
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

        // 매 프레임 속도 실시간 갱신 (탱커형/스피드형 및 둔화 디버프 대응)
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