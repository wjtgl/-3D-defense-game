using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의 : 기획자님의 요구 사양에 맞춰 속도 폭주를 완전히 차단하고, 
// 타워 디펜스 고유의 원래 정속으로 부드럽게 주행시키는 최종 제어 엔진
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterMovement : MonoBehaviour
{
    [Header("경로 설정 (노선 분리용)")]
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
            agent.updateRotation = false; // 내비메쉬 자체 회전 튕김 차단
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; // 몬스터끼리 밀치기 방지
        }

        Collider col = GetComponent<Collider>();
        if (col != null) { col.isTrigger = true; }
    }

    void Start()
    {
        startTime = Time.time;
        StartCoroutine(SafeSpawnAndStartRoutine());
    }

    IEnumerator SafeSpawnAndStartRoutine()
    {
        yield return new WaitForSeconds(0.02f);

        Transform[] rawPath = (pathIndex == 0) ? Waypoints.path1Points : Waypoints.path2Points;

        if (rawPath == null || rawPath.Length == 0) yield break;

        // 1. 소환 위치를 첫 번째 포인트로 강제 이동
        transform.position = new Vector3(rawPath[0].position.x, transform.position.y, rawPath[0].position.z);
        yield return null;

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(transform.position);

            // 2. 경로의 모든 포인트를 순차적으로 이동하도록 명령
            // 첫 번째 포인트 이후의 모든 포인트들을 순서대로 통과하게 만듭니다.
            for (int i = 1; i < rawPath.Length; i++)
            {
                if (rawPath[i] != null)
                {
                    agent.SetDestination(rawPath[i].position);

                    // 3. 해당 포인트에 도달할 때까지 대기 (도착 거리는 0.5f로 설정)
                    yield return new WaitUntil(() =>
                        agent.remainingDistance < 0.5f && !agent.pathPending);
                }
            }
            finalGoalPosition = rawPath[rawPath.Length - 1].position;
        }

        UpdateAgentSpeed();
        isReadyToNavigate = true;
    }

    void Update()
    {
        if (!isReadyToNavigate || enemyStats == null || agent == null || !agent.isOnNavMesh) return;

        UpdateAgentSpeed();

        // 파란색 선로 정중앙 자석 고정 및 이동 방향 회전
        if (agent.hasPath)
        {
            Vector3 blueLineTarget = agent.steeringTarget;
            Vector3 currentPos = transform.position;

            Vector3 lockedCenter = new Vector3(blueLineTarget.x, currentPos.y, blueLineTarget.z);
            transform.position = Vector3.Lerp(currentPos, lockedCenter, Time.deltaTime * 7.0f);

            if (agent.velocity.sqrMagnitude > 0.05f)
            {
                Vector3 lookDir = agent.velocity.normalized;
                lookDir.y = 0;
                if (lookDir != Vector3.zero)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 12.0f);
                }
            }
        }

        // 목적지 도달 체크
        float distanceToGoal = Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), new Vector3(finalGoalPosition.x, 0, finalGoalPosition.z));
        if (distanceToGoal < 0.5f)
        {
            OnReachGoal();
        }
    }

    void UpdateAgentSpeed()
    {
        if (agent == null || enemyStats == null || !agent.isOnNavMesh) return;

        float baseSpeed = enemyStats.GetCurrentSpeed();
        float finalSpeed = isDashing ? baseSpeed * dashMultiplier : baseSpeed;

        // 소환 직후엔 가속도를 0으로 묶어 순간적인 튀는 현상 봉쇄
        if (Time.time - startTime < 0.5f)
        {
            agent.acceleration = 0f;
        }
        else
        {
            agent.acceleration = isDashing ? 50f : 8f;
        }

        agent.speed = finalSpeed;
        agent.angularSpeed = 180f;
    }

    public void TriggerDash(float multiplier, float duration)
    {
        if (this == null || gameObject == null || !gameObject.activeInHierarchy) return;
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
        if (other.CompareTag("Goal"))
        {
            OnReachGoal();
        }
    }

    void OnReachGoal()
    {
        if (!isReadyToNavigate) return;
        isReadyToNavigate = false;

        if (GameManager.instance != null && !GameManager.instance.isGameOver)
        {
            GameManager.instance.TakeBaseDamage(enemyStats != null ? enemyStats.baseDamage : 10);
        }
        Destroy(gameObject);
    }
}