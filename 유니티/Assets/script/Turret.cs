using UnityEngine;


public class Turret : MonoBehaviour
{
    public float range = 15f;
    public Transform partToRotate;
    public float turnSpeed = 10f;

    [Header("사격 및 이펙트")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public GameObject muzzleFlashPrefab; // 발사 이펙트 프리팹
    public float fireRate = 1f;
    private float fireCountdown = 0f;

    private Transform target;
    private bool isSelected = false;

    void Start() { InvokeRepeating("UpdateTarget", 0f, 0.5f); }

    void OnMouseDown()
    {
        // 최신 방식의 오브젝트 검색 (에러 방지용)
        Turret[] allTurrets = Object.FindObjectsByType<Turret>(FindObjectsSortMode.None);
        foreach (Turret t in allTurrets) t.isSelected = false;
        isSelected = true;
        Debug.Log(gameObject.name + " 선택됨! Q/E로 90도 회전 가능.");
    }

    void Update()
    {
        // 1. 수동 회전 (선택 시 Q, E)
        if (isSelected)
        {
            if (Input.GetKeyDown(KeyCode.Q)) partToRotate.Rotate(0f, -90f, 0f);
            if (Input.GetKeyDown(KeyCode.E)) partToRotate.Rotate(0f, 90f, 0f);
        }

        // 2. 자동 조준 (선택되지 않았을 때만 작동)
        if (target != null && !isSelected)
        {
            Vector3 dir = target.position - transform.position;
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            Vector3 rotation = Quaternion.Slerp(partToRotate.rotation, lookRotation, Time.deltaTime * turnSpeed).eulerAngles;
            partToRotate.rotation = Quaternion.Euler(0f, rotation.y, 0f);
        }

        // 3. 사격 로직
        if (target == null) return;

        if (fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }
        fireCountdown -= Time.deltaTime;
    }

    void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                nearestEnemy = enemy;
            }
        }
        target = (nearestEnemy != null && shortestDistance <= range) ? nearestEnemy.transform : null;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        // 총알 소환
        GameObject bulletGO = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Bullet bullet = bulletGO.GetComponent<Bullet>();
        if (bullet != null) bullet.Seek(target);

        // 발사 이펙트 소환
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, firePoint.position, firePoint.rotation);
            Destroy(flash, 0.5f); // 0.5초 뒤 자동 삭제
        }
    }
}