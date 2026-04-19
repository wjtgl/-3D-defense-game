using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public float speed = 10f;
    private Transform target;
    private int waypointIndex = 0;

    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }

        // 웨이포인트 데이터가 있는지 다시 확인
        if (Waypoints.points != null && Waypoints.points.Length > 0)
        {
            target = Waypoints.points[0];
        }
        else
        {
            Debug.LogError("웨이포인트가 설정되지 않았습니다! Waypoints 스크립트를 확인하세요.");
        }
    }

    void Update()
    {
        if (target == null) return;

        // 1. 방향 계산 (Y축 차이를 무시하고 수평 거리만 계산)
        Vector3 targetPos = new Vector3(target.position.x, transform.position.y, target.position.z);
        Vector3 dir = targetPos - transform.position;

        // 2. 이동
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        // 3. 회전
        if (dir != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
        }

        // 4. 도착 판정 (거리를 0.5f로 넉넉하게 수정)
        if (Vector3.Distance(transform.position, targetPos) <= 0.5f)
        {
            GetNextWaypoint();
        }
    }

    void GetNextWaypoint()
    {
        // 다음 인덱스로 넘어가기 전에 마지막인지 체크
        if (waypointIndex >= Waypoints.points.Length - 1)
        {
            Debug.Log("마지막 지점 도달!");
            Destroy(gameObject);
            return;
        }

        waypointIndex++; // 다음 번호로 이동
        target = Waypoints.points[waypointIndex];

        Debug.Log("다음 웨이포인트로 이동: " + waypointIndex);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal")) Destroy(gameObject);
    }
}
