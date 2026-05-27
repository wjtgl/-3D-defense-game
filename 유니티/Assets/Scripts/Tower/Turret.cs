using UnityEngine;

public class Turret : MonoBehaviour
{
    [Header("타워 정보 (CSV 데이터 연동)")]
    public int towerID;
    public string towerName;
    public int currentLevel;
    public float damage;
    public float range;
    public float fireRate; // CSV의 Attack_Speed 값 (낮을수록 연사)
    private float fireCountdown = 0f;

    [Header("공격 모드 설정")]
    public bool canAttackStealth;
    public bool canAttackAir;
    public bool isArcAttack;      // 알약 3레벨용 포물선 여부

    [Header("연결 오브젝트")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform partToRotate;
    public Transform target;
    public Node parentNode;

    private bool isSelected = false;

    void Start() => InvokeRepeating("UpdateTarget", 0f, 0.2f);

    public void UpdateTowerStats(int id)
    {
        this.towerID = id;
        if (DataManager.instance == null) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == id);
        if (data != null)
        {
            this.towerName = data.Tower_Name;
            this.currentLevel = data.Level;
            this.damage = data.Damage;
            this.range = data.Range;
            this.fireRate = data.Attack_Speed;

            // --- A-P 1 (박스형) 규칙 ---
            if (towerName == "A-P 1" || towerName == "Purge")
            {
                // 1, 2레벨: 지상 단일 / 3레벨: 은신+공중+연사(데이터값에 의함)
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = (currentLevel >= 3);
                isArcAttack = false;
            }
            // --- Quantum Pill (알약형) 규칙 ---
            else if (towerName == "Quantum Pill")
            {
                // 1, 2레벨: 지상 범위 / 3레벨: 포물선 범위+은신감지
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = false;
                isArcAttack = (currentLevel == 3);
            }
        }
    }

    void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemyObj in enemies)
        {
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if (enemy == null) continue;

            // 지상(탱커, 웜)은 통과 / 은신, 공중은 레벨 트리거 체크
            if (enemy.isStealth && !canAttackStealth) continue;
            if (enemy.isAir && !canAttackAir) continue;

            float dist = Vector3.Distance(transform.position, enemyObj.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearestEnemy = enemyObj;
            }
        }

        if (nearestEnemy != null && shortestDistance <= range) target = nearestEnemy.transform;
        else target = null;
    }

    void Update()
    {
        if (isSelected)
        {
            if (Input.GetKeyDown(KeyCode.F)) BuildManager.instance.UpgradeTurret(parentNode, this);
            if (Input.GetKeyDown(KeyCode.X)) BuildManager.instance.SellTurret(parentNode, this);
        }

        if (target == null) return;

        RotateTowardsTarget();

        // 발사 타이머 (fireRate가 높을수록 연사 속도가 빨라짐)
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
        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.Seek(target, damage, isArcAttack);

            Enemy e = target.GetComponent<Enemy>();
            if (e != null && e.isStealth && canAttackStealth) e.OnDetected();
        }

        // 공격 효과음 재생 (타워 종류별 인덱스로 재생)
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayAttackSFX(GetTowerTypeIndex());
    }

    void RotateTowardsTarget()
    {
        Vector3 dir = target.position - transform.position;
        if (dir == Vector3.zero) return;
        Quaternion lookRot = Quaternion.LookRotation(dir);
        Vector3 rotation = Quaternion.Lerp(partToRotate.rotation, lookRot, Time.deltaTime * 10f).eulerAngles;
        partToRotate.rotation = Quaternion.Euler(0f, rotation.y, 0f);
    }

    void OnMouseDown()
    {
        // 기존에 선택된 모든 타워 deselect
        foreach (Turret t in FindObjectsByType<Turret>(FindObjectsSortMode.None))
            t.Deselect();

        isSelected = true;
        TowerInterface.Instance?.OpenUI(this);
    }

    public void Deselect() => isSelected = false;

    // towerID 범위로 타워 종류 인덱스 반환 (SFX 배열 인덱스용)
    // 0: Purge, 1: Quantum Pill, 2: Interrupt
    private int GetTowerTypeIndex()
    {
        if (towerID >= 10000 && towerID <= 10002) return 0;
        if (towerID >= 10003 && towerID <= 10005) return 1;
        if (towerID >= 10006 && towerID <= 10008) return 2;
        return 0;
    }
}