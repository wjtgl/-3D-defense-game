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
    private Vector3 finalGoalPosition;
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

        for (int i = 1; i < rawPath.Length; i++)
        {
            if (rawPath[i] == null) continue;
            agent.SetDestination(rawPath[i].position);
            while (agent.pathPending) yield return null;
            while (agent.enabled && agent.remainingDistance > 0.5f) yield return null;
        }
        isReadyToNavigate = true;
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
        float baseSpeed = enemyStats.GetCurrentSpeed();
        agent.speed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;
        agent.acceleration = (Time.time - startTime < 0.5f) ? 0f : 8f;
    }

    // ★ Enemy.cs에서 호출하는 핵심 대시 기능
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
    void OnReachGoal() { GameManager.instance?.TakeBaseDamage(enemyStats?.baseDamage ?? 10); Destroy(gameObject); }
}