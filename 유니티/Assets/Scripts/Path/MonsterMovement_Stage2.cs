using System.Collections;
using UnityEngine;

// 정의: Stage 2 전용 웨이포인트 기반 이동 스크립트
// NavMesh 없이 순수 웨이포인트로 경로를 따라 이동합니다.
public class MonsterMovement_Stage2 : MonoBehaviour
{
    [Header("경로 설정")]
    // 0: LeftA, 1: RightA, 2: LeftB, 3: RightB
    public int pathIndex = 0;

    private Enemy enemyStats;
    private Transform[] currentPath;
    private int waypointIndex = 0;
    private bool isDashing = false;
    private float dashMultiplier = 1.0f;
    private bool hasFinished = false;

    void Start()
    {
        enemyStats = GetComponent<Enemy>();
        StartCoroutine(InitAndMove());
    }

    IEnumerator InitAndMove()
    {
        // 경로 데이터 로드 대기
        yield return new WaitUntil(() => GetCurrentPath() != null);

        currentPath = GetCurrentPath();
        if (currentPath == null || currentPath.Length == 0) yield break;

        // 스폰 위치를 첫 번째 웨이포인트로 설정
        transform.position = new Vector3(
            currentPath[0].position.x,
            currentPath[0].position.y,
            currentPath[0].position.z
        );

        waypointIndex = 1;

        // 웨이포인트 순차 이동
        while (waypointIndex < currentPath.Length)
        {
            if (GameManager.instance != null && GameManager.instance.isGameOver) yield break;

            Transform target = currentPath[waypointIndex];
            Vector3 targetPos = target.position;

            while (Vector3.Distance(transform.position, targetPos) > 0.1f)
            {
                if (GameManager.instance != null && GameManager.instance.isGameOver) yield break;

                // 스턴/슬로우 포함한 현재 속도 적용
                float speed = enemyStats != null ? enemyStats.GetCurrentSpeed() : 1f;
                if (isDashing) speed *= dashMultiplier;

                transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

                // 이동 방향으로 부드럽게 회전
                Vector3 dir = (targetPos - transform.position).normalized;
                if (dir != Vector3.zero)
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation,
                        Quaternion.LookRotation(dir),
                        Time.deltaTime * 12f);

                yield return null;
            }

            waypointIndex++;
        }

        // 마지막 웨이포인트 도달 = 기지 침공
        OnReachGoal();
    }

    // pathIndex에 따라 경로 배열 반환
    Transform[] GetCurrentPath()
    {
        return pathIndex switch
        {
            0 => Waypoints_Stage2.path1Points, // LeftA
            1 => Waypoints_Stage2.path2Points, // RightA
            2 => Waypoints_Stage2.path3Points, // LeftB
            3 => Waypoints_Stage2.path4Points, // RightB
            _ => Waypoints_Stage2.path1Points
        };
    }

    // Enemy.cs의 진화 기믹에서 호출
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
        // Goal 태그 오브젝트에 닿으면 기지 침공 처리
        if (other.CompareTag("Goal")) OnReachGoal();
    }

    void OnReachGoal()
    {
        if (hasFinished) return;
        hasFinished = true;

        if (GameManager.instance != null && !GameManager.instance.isGameOver)
            GameManager.instance.TakeBaseDamage(enemyStats?.baseDamage ?? 10);

        Destroy(gameObject);
    }
}