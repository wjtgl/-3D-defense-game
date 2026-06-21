using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    public int pathIndex = 0;
    private NavMeshAgent agent;
    private Enemy enemyStats;
    private bool hasFinished = false;

    // ★ 대시 기능 추가 (에러 해결 핵심)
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
            agent.updateRotation = false; // 회전은 코드로 제어
        }
    }

    void Start() => StartCoroutine(SafeSpawnAndStartRoutine());

    IEnumerator SafeSpawnAndStartRoutine()
    {
        Transform[] rawPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;
        if (rawPath == null || rawPath.Length == 0) yield break;
        transform.position = new Vector3(rawPath[0].position.x, transform.position.y, rawPath[0].position.z);
        agent.enabled = true;
        yield return new WaitForEndOfFrame();

        for (int i = 1; i < rawPath.Length; i++)
        {
            if (rawPath[i] == null) continue;
            agent.SetDestination(rawPath[i].position);
            while (agent.pathPending) yield return null;
            while (agent.enabled && agent.remainingDistance > 0.5f) yield return null;
        }
        OnReachGoal();
    }

    void Update()
    {
        if (hasFinished || !agent.enabled || !agent.isOnNavMesh) return;

        float baseSpeed = enemyStats.GetCurrentSpeed();
        agent.speed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;
        agent.acceleration = 50f;
        agent.angularSpeed = 360f;

        // 회전만 부드럽게 처리, 위치 보정은 NavMesh에 맡김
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

    // ★ [에러 해결]: Enemy.cs에서 호출하는 함수 정의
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

    public void OnReachGoal()
    {
        if (enemyStats != null && enemyStats.IsDeadCheck()) return;
        if (hasFinished) return;

        hasFinished = true;
        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats?.baseDamage ?? 10);

        Destroy(gameObject);
    }
}