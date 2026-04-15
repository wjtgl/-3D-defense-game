using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public float speed = 5f;       // 이동 속도
    private Transform target;      // 현재 목표 지점
    private int waypointIndex = 0; // 몇 번째 지점인지

    void Start()
    {
        // 1. 게임 시작 시 첫 번째 웨이포인트를 목표로 설정
        if (Waypoints.points != null && Waypoints.points.Length > 0)
        {
            target = Waypoints.points[0];
        }
    }

    void Update()
    {
        if (target == null) return;

        Vector3 dir = target.position - transform.position;
        // Y축 높이 차이 무시 (평면 이동 강조)
        dir.y = 0;

        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        // 목표 방향으로 부드럽게 회전
        if (dir != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }

        // 도달 판정 범위를 0.5f로 확대
        if (Vector3.Distance(transform.position, target.position) <= 0.5f)
        {
            GetNextWaypoint();
        }
    }

    void GetNextWaypoint()
    {
        // 마지막 지점에 도착하면 삭제
        if (waypointIndex >= Waypoints.points.Length - 1)
        {
            Destroy(gameObject);
            return;
        }

        // 다음 지점으로 목표 변경
        waypointIndex++;
        target = Waypoints.points[waypointIndex];
    }
}
