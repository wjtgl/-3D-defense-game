using UnityEngine;

public class Turret : MonoBehaviour
{
    [Header("타워 정보 (CSV 데이터 연동)")]
    public int towerID;
    public string towerName;
    public int currentLevel;
    public float damage;
    public float range;
    public float fireRate;
    public int twrSkillID;

    private float fireCountdown = 0f;

    [Header("공격 모드 설정")]
    public bool canAttackStealth;
    public bool canAttackAir;
    public bool isArcAttack;

    [Header("연결 오브젝트")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform partToRotate;
    public Transform target;
    public Node parentNode;

    [Header("사거리 인디케이터")]
    private RangeIndicator rangeIndicator;

    private bool isSelected = false;
    private LayerMask obstacleMask;

    void Start()
    {
        obstacleMask = LayerMask.GetMask("Obstacle");
        InvokeRepeating("UpdateTarget", 0f, 0.2f);
        CreateRangeIndicator();
    }

    void CreateRangeIndicator()
    {
        GameObject indicatorObj = new GameObject("RangeIndicator");
        indicatorObj.transform.position = transform.position;
        indicatorObj.transform.SetParent(transform);

        rangeIndicator = indicatorObj.AddComponent<RangeIndicator>();
        rangeIndicator.obstacleMask = LayerMask.GetMask("Obstacle");
        rangeIndicator.groundMask = LayerMask.GetMask("Ground");

        indicatorObj.SetActive(false);
    }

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
            this.twrSkillID = data.TWR_Skill_ID;

            if (towerName == "Purge" || towerName == "A-P 1")
            {
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = (currentLevel >= 3);
                isArcAttack = false;
            }
            else if (towerName == "Quantum Pill")
            {
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = false;
                isArcAttack = (currentLevel == 3);
            }
            else if (towerName == "Interrupt")
            {
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = (currentLevel >= 3);
                isArcAttack = false;
            }
        }
    }

    void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        LayerMask obstacleMask = LayerMask.GetMask("Obstacle");

        foreach (GameObject enemyObj in enemies)
        {
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if (enemy == null) continue;

            if (enemy.isStealth && !canAttackStealth) continue;
            if (enemy.isAir && !canAttackAir) continue;

            float dist = Vector3.Distance(transform.position, enemyObj.transform.position);
            if (dist > range) continue;

            // 장애물 Raycast 체크
            Vector3 dirToEnemy = (enemyObj.transform.position - transform.position).normalized;
            if (Physics.Raycast(transform.position, dirToEnemy, dist, obstacleMask))
                continue; // 장애물에 막히면 타겟으로 삼지 않음

            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearestEnemy = enemyObj;
            }
        }

        if (nearestEnemy != null) target = nearestEnemy.transform;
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

        if (fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }
        fireCountdown -= Time.deltaTime;
    }

    void Shoot()
    {
        // BlasterTower가 있으면 발사 담당을 넘김
        if (GetComponent<BlasterTower>() != null) return;

        if (bulletPrefab == null || firePoint == null) return;

        GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.Seek(target, damage, isArcAttack);
            bullet.twrSkillID = this.twrSkillID;

            Enemy e = target.GetComponent<Enemy>();
            if (e != null && e.isStealth && canAttackStealth) e.OnDetected();
        }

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
        foreach (Turret t in FindObjectsByType<Turret>(FindObjectsSortMode.None))
            t.Deselect();

        isSelected = true;
        TowerInterface.Instance?.OpenUI(this);
        ShowRangeIndicator(true);
    }

    public void Select()
    {
        isSelected = true;
        ShowRangeIndicator(true);
    }

    public void Deselect()
    {
        isSelected = false;
        ShowRangeIndicator(false);
    }

    public void ShowRangeIndicator(bool show)
    {
        if (rangeIndicator == null) return;

        rangeIndicator.gameObject.SetActive(show);

        if (show)
            rangeIndicator.SetRange(range);
    }

    private int GetTowerTypeIndex()
    {
        if (towerID >= 10000 && towerID <= 10002) return 0;
        if (towerID >= 10005 && towerID <= 10007) return 1;
        if (towerID >= 10008 && towerID <= 10010) return 2;
        return 0;
    }
}