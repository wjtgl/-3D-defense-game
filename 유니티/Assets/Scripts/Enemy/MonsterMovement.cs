using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의 : 기획자님의 요구 사양에 맞춰 속도 폭주를 완전히 차단하고, 타워 디펜스 고유의 원래 정속으로 부드럽게 주행시키는 최종 제어 엔진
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

        Vector3 startSpawnPos = transform.position;
        finalGoalPosition = transform.position;

        if (rawPath != null && rawPath.Length > 0)
        {
            if (rawPath[0] != null) startSpawnPos = rawPath[0].position;
            if (rawPath.Length > 1 && rawPath[1] != null) finalGoalPosition = rawPath[1].position;
        }

        // 1번 위치 한가운데 정확히 고정 소환
        transform.position = new Vector3(startSpawnPos.x, transform.position.y, startSpawnPos.z);
        yield return null;

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(transform.position);
            agent.SetDestination(finalGoalPosition);
        }

        UpdateAgentSpeed();
        isReadyToNavigate = true;
    }

    void Update()
    {
        if (!isReadyToNavigate || enemyStats == null || agent == null || !agent.isOnNavMesh) return;

        // 매 프레임 스피드 오차 원천 교정
        UpdateAgentSpeed();

        // 파란색 선로 정중앙 자석 고정
        if (agent.hasPath)
        {
            Vector3 blueLineTarget = agent.steeringTarget;
            Vector3 currentPos = transform.position;

            Vector3 lockedCenter = new Vector3(blueLineTarget.x, currentPos.y, blueLineTarget.z);
            transform.position = Vector3.Lerp(currentPos, lockedCenter, Time.deltaTime * 7.0f);

            // 이동 방향 회전 마감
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

        // 2번 영역 도달 시 소멸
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

        // ★ [스폰 폭주 박멸]: 소환 직후엔 가속도를 0으로 묶어 순간적인 튀는 현상을 원천 봉쇄합니다.
        if (Time.time - startTime < 0.5f)
        {
            agent.acceleration = 0f;
        }
        else
        {
            agent.acceleration = isDashing ? 50f : 8f; // 정상 주행 시엔 완만한 가속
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
            Debug.Log($"<color=lime><b>[디펜스 주행 완벽 종결]</b></color> 원래 정속으로 안정적으로 완주 골인!");
        }
        Destroy(gameObject);
    }
}