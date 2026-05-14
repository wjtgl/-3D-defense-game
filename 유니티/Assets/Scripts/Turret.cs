using UnityEngine;

public class Turret : MonoBehaviour
{
    public int towerID;
    public float damage;
    public float range;
    public float fireRate;
    private float fireCountdown = 0f;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform partToRotate;
    public Transform target;
    public Node parentNode; // 설치된 Node 참조

    void Start() => InvokeRepeating("UpdateTarget", 0f, 0.5f);

    public void UpdateTowerStats(int id)
    {
        this.towerID = id;
        if (DataManager.instance != null)
        {
            TowerData data = DataManager.instance.towerTable.Find(x => x.ID == id);
            if (data != null)
            {
                this.damage = data.Damage;
                this.range = data.Range;
                this.fireRate = data.Attack_Speed;
            }
        }
    }

    void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;
        foreach (GameObject enemy in enemies)
        {
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearestEnemy = enemy;
            }
        }
        if (nearestEnemy != null && shortestDistance <= range) target = nearestEnemy.transform;
        else target = null;
    }

    void Update()
    {
        if (target == null) return;
        Vector3 dir = target.position - transform.position;
        Quaternion lookRot = Quaternion.LookRotation(dir);
        Vector3 rotation = Quaternion.Lerp(partToRotate.rotation, lookRot, Time.deltaTime * 10f).eulerAngles;
        partToRotate.rotation = Quaternion.Euler(0f, rotation.y, 0f);
        if (fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }
        fireCountdown -= Time.deltaTime;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;
        GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        bulletObj.GetComponent<Bullet>()?.Seek(target, damage);
    }

    void OnMouseDown()
    {
        // TowerPlaceUI가 열려있으면 타워 인터페이스 열지 않음
        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen) return;
        TowerInterface.Instance?.OpenUI(this);
    }
}