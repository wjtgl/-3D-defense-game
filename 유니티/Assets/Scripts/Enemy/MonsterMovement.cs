using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    public int pathIndex = 0;
    private NavMeshAgent agent;
    private Enemy enemyStats;
    private bool isDashing = false;
    private bool isReadyToNavigate = false;
    private float dashMultiplier = 1.0f;
    private float startTime;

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
        }
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Start()
    {
        startTime = Time.time;
        StartCoroutine(SafeSpawnAndStartRoutine());
    }

    IEnumerator SafeSpawnAndStartRoutine()
    {
        Transform[] rawPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (rawPath == null || rawPath.Length == 0) yield break;

        transform.position = new Vector3(rawPath[0].position.x, transform.position.y, rawPath[0].position.z);
        agent.enabled = true;
        yield return new WaitForEndOfFrame();

        // 1. 순차 이동
        for (int i = 1; i < rawPath.Length; i++)
        {
            if (rawPath[i] == null) continue;
            agent.SetDestination(rawPath[i].position);
            while (agent.pathPending) yield return null;
            while (agent.enabled && agent.remainingDistance > 0.5f) yield return null;
        }

        // 2. 마지막 포인트 도달 시 삭제 처리
        OnReachGoal();
    }

    void Update()
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;
        UpdateAgentSpeed();

        if (agent.hasPath)
        {
            Vector3 target = agent.steeringTarget;
            transform.position = Vector3.Lerp(transform.position, new Vector3(target.x, transform.position.y, target.z), Time.deltaTime * 7f);

            Vector3 vel = agent.desiredVelocity;
            if (vel.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z)), Time.deltaTime * 12f);
        }
    }

    void UpdateAgentSpeed()
    {
        // enemyStats.GetCurrentSpeed()는 float를 반환합니다.
        float baseSpeed = enemyStats.GetCurrentSpeed();

        // 최종 속도 역시 float로 계산됩니다.
        agent.speed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;

        // 가속도(acceleration)도 float형으로 제어됩니다.
        agent.acceleration = (Time.time - startTime < 0.5f) ? 0f : 8f;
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

    // Goal 태그 충돌 시 혹은 순회 완료 시 호출
    private void OnTriggerEnter(Collider other) { if (other.CompareTag("Goal")) OnReachGoal(); }

    void OnReachGoal()
    {
        // 몬스터 삭제 전, 마지막으로 기지에 데미지를 1회만 전달
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
        {
            GameManager.instance.TakeBaseDamage(enemyStats?.baseDamage ?? 10);
        }

        // 확실한 삭제
        Destroy(gameObject);
    }
}