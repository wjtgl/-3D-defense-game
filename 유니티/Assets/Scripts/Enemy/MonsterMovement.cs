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

<<<<<<< Updated upstream
        // 스폰 위치로 이동
=======
>>>>>>> Stashed changes
        transform.position = new Vector3(rawPath[0].position.x, transform.position.y, rawPath[0].position.z);

        agent.enabled = true;
        agent.speed = 0f;
        agent.acceleration = 0f;

        yield return new WaitForEndOfFrame();

<<<<<<< Updated upstream
        // NavMesh 위에 강제로 올리기
        if (!agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
            yield return new WaitForEndOfFrame();
        }

        // 그래도 NavMesh 위에 없으면 중단
        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning($"[MonsterMovement] {gameObject.name} NavMesh 위에 배치 실패");
            yield break;
        }

        // 순차 이동
=======
>>>>>>> Stashed changes
        for (int i = 1; i < rawPath.Length; i++)
        {
            if (rawPath[i] == null) continue;
            agent.SetDestination(rawPath[i].position);

            // 경로 계산 완료까지 대기
            yield return new WaitUntil(() => !agent.pathPending);

            // NavMesh 위에 있을 때만 remainingDistance 체크
            while (agent.enabled && agent.isOnNavMesh && agent.remainingDistance > 0.5f)
                yield return null;
        }

        OnReachGoal();
    }

    void Update()
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;
        UpdateAgentSpeed();

        if (agent.hasPath)
        {
            Vector3 target = agent.steeringTarget;
            // ★ 속도감 밸런싱: 뒤의 3f를 낮추면(예: 2f) 더 묵직하게 움직입니다.
            transform.position = Vector3.Lerp(transform.position, new Vector3(target.x, transform.position.y, target.z), Time.deltaTime * 3f);

            Vector3 vel = agent.desiredVelocity;
            if (vel.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(vel.x, 0, vel.z)), Time.deltaTime * 12f);
        }
    }

    void UpdateAgentSpeed()
    {
<<<<<<< Updated upstream
<<<<<<< Updated upstream
        // Enemy.cs의 GetCurrentSpeed()는 스턴 여부에 따라 0 또는 currentSpeed를 반환.
        float baseSpeed = enemyStats.GetCurrentSpeed();

        // 대쉬 중이면 배율을 곱하고, 아니면 기본 속도를 사용합니다.
        // * 0.1f: CSV 수치(예: 10)를 NavMesh 월드 단위(예: 1.0)로 보정하는 계수.
        agent.speed = (isDashing ? baseSpeed * dashMultiplier : baseSpeed) * 0.1f;

        // 소환 직후 0.5초간 가속도를 0으로 묶어 순간 튀는 현상을 방지.
        agent.acceleration = (Time.time - startTime < 0.5f) ? 0f : 8f;
=======
=======
>>>>>>> Stashed changes
        float baseSpeed = enemyStats.GetCurrentSpeed();
        agent.speed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;

        // 가속도를 낮게 설정하여 갑자기 튀어 나가는 현상 방지
        agent.acceleration = (Time.time - startTime < 0.5f) ? 0f : 5f;
        agent.angularSpeed = 180f;
<<<<<<< Updated upstream
>>>>>>> Stashed changes
=======
>>>>>>> Stashed changes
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

    private void OnTriggerEnter(Collider other) { if (other.CompareTag("Goal")) OnReachGoal(); }

    void OnReachGoal()
    {
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
        {
            GameManager.instance.TakeBaseDamage(enemyStats?.baseDamage ?? 10);
        }
        Destroy(gameObject);
    }
}