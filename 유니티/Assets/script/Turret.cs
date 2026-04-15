using Unity.Android.Gradle;
using UnityEditor.Rendering;
using UnityEngine;

public class Turret : MonoBehaviour
{
    public float range = 15f;        // 사거리 (Collider와 맞추기)
    public Transform partToRotate;   // 회전할 포탑의 윗부분
    public float turnSpeed = 10f;    // 회전 속도

    private Transform target;        // 현재 조준 중인 적

    void Start()
    {
        // 0.5초마다 한 번씩 가장 가까운 적을 찾는 함수 실행 (성능 최적화)
        InvokeRepeating("UpdateTarget", 0f, 0.5f);
    }

    void UpdateTarget()
    {
        // "Enemy" 태그를 가진 모든 오브젝트를 찾음
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distanceToEnemy = Vector3.Distance(transform.position, enemy.transform.position);
            if (distanceToEnemy < shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy;
            }
        }

        // 가장 가까운 적이 사거리 안에 있으면 타겟으로 설정
        if (nearestEnemy != null && shortestDistance <= range)
        {
            target = nearestEnemy.transform;
        }
        else
        {
            target = null;
        }
    }

    void Update()
    {
        if (target == null) return;

        // 타겟을 향해 회전하는 로직
        Vector3 dir = target.position - transform.position;
        Quaternion lookRotation = Quaternion.LookRotation(dir);
        Vector3 rotation = Quaternion.Lerp(partToRotate.rotation, lookRotation, Time.deltaTime * turnSpeed).eulerAngles;
        partToRotate.rotation = Quaternion.Euler(0f, rotation.y, 0f); // Y축만 회전 (좌우 회전)
    }
}
