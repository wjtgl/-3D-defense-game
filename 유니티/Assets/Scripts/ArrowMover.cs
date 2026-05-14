using UnityEngine;
using System.Collections;

// 화살표 오브젝트가 웨이포인트 경로를 따라 이동하는 스크립트
// 씬의 빈 오브젝트(ArrowManager)에 붙임
public class ArrowMover : MonoBehaviour
{
    [Header("화살표 프리팹")]
    public GameObject arrowPrefab;

    [Header("이동 설정")]
    public float moveSpeed = 3f;    // 화살표 이동 속도
    public float spawnInterval = 1f; // 화살표 스폰 간격 (초)

    void Start()
    {
        StartCoroutine(WaitAndInit());
    }

    IEnumerator WaitAndInit()
    {
        // Waypoints.Awake()가 먼저 실행되도록 한 프레임 대기
        yield return null;

        // 두 경로 모두 스폰 시작
        if (Waypoints.path1Points != null && Waypoints.path1Points.Length > 0)
            StartCoroutine(SpawnArrows(Waypoints.path1Points));

        if (Waypoints.path2Points != null && Waypoints.path2Points.Length > 0)
            StartCoroutine(SpawnArrows(Waypoints.path2Points));
    }

    // 일정 간격으로 화살표를 스폰하는 코루틴
    IEnumerator SpawnArrows(Transform[] path)
    {
        while (true)
        {
            // 화살표 생성 후 이동 코루틴 시작
            GameObject arrow = Instantiate(arrowPrefab, path[0].position, Quaternion.identity);
            StartCoroutine(MoveArrow(arrow, path));
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    // 화살표가 경로를 따라 이동하다가 끝점 도달 시 Destroy
    IEnumerator MoveArrow(GameObject arrow, Transform[] path)
    {
        int index = 0;

        while (arrow != null)
        {
            if (index >= path.Length)
            {
                // 마지막 웨이포인트 도달 시 제거
                Destroy(arrow);
                yield break;
            }

            Transform target = path[index];
            Vector3 targetPos = new Vector3(target.position.x, arrow.transform.position.y, target.position.z);
            Vector3 dir = targetPos - arrow.transform.position;

            // 목표 방향으로 회전 (화살표 머리가 X축 방향이므로 Y축 -90도 보정)
            if (dir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, -1f, 0f);
                arrow.transform.rotation = Quaternion.Slerp(arrow.transform.rotation, targetRot, Time.deltaTime * 10f);
            }

            // 목표 지점으로 이동
            arrow.transform.position = Vector3.MoveTowards(
                arrow.transform.position,
                targetPos,
                moveSpeed * Time.deltaTime
            );

            // 목표 지점 도달 시 다음 웨이포인트로
            if (Vector3.Distance(arrow.transform.position, targetPos) <= 0.1f)
                index++;

            yield return null;
        }
    }
}