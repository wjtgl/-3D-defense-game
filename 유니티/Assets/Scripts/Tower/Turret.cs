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

    // ★ [데이터 실시간 연동] 스킬 테이블(스킬.csv)의 디버프 ID를 저장하는 전용 슬롯
    public int twrSkillID;

    private float fireCountdown = 0f;

    [Header("공격 모드 설정")]
    public bool canAttackStealth;
    public bool canAttackAir;
    public bool isArcAttack;      // 알약 3레벨(10007)용 포물선 여부

    [Header("연결 오브젝트")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public Transform partToRotate;
    public Transform target;
    public Node parentNode;

    private bool isSelected = false;

    void Start() => InvokeRepeating("UpdateTarget", 0f, 0.2f);

    /// <summary>
    /// 실제 타워.csv 마스터 데이터 시트의 규칙대로 타워 스탯 및 스킬 ID를 완벽 동기화합니다.
    /// </summary>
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

            // ★ 데이터 시트의 타워 스킬 ID (60001 ~ 60004 또는 -1)를 자동으로 주입합니다.
            this.twrSkillID = data.TWR_Skill_ID;

            // ── [분기 1] Purge 타워 규칙 (ID: 10000 ~ 10002) ──
            if (towerName == "Purge" || towerName == "A-P 1")
            {
                // 1, 2레벨: 지상 단일 / 3레벨: 은신 감지 가능 (Detection: 2)
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = (currentLevel >= 3); // 3레벨 Delete Cannon 공중 공격 가능
                isArcAttack = false;
            }
            // ── [분기 2] Quantum Pill 타워 규칙 (ID: 10005 ~ 10007) ──
            else if (towerName == "Quantum Pill")
            {
                // 1, 2레벨: 지상 범위 슬로우 / 3레벨: 은신 감지 + 포물선 범위 박격포(Attack_Type: 3)
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = false; // 알약은 공중 공격 불가능
                isArcAttack = (currentLevel == 3); // 3레벨 Viral Suppressor일 때만 포물선 공격
            }
            // ── [분기 3] Interrupt 타워 규칙 (ID: 10008 ~ 10010) ──
            else if (towerName == "Interrupt")
            {
                // 1레벨: 지상 정지 / 2레벨: 정지 스킬 장착 / 3레벨: 공중 + 은신(Detection: 3) 정지 타격
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = (currentLevel >= 3); // 3레벨 Arc Overload 공중 공격 가능
                isArcAttack = false;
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

            // 은신 유닛 및 공중 유닛 공격 불가능 시 타겟팅 타단 규칙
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

        // 발사 타이머 (공격 속도가 반영됨)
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
            // 1. 총알에게 포탄 정보 및 포물선 여부 전달
            bullet.Seek(target, damage, isArcAttack);

            // ★★★ [중요: 디버프 전달] ★★★
            // 총알에게 이 타워가 시트에서 로드해 온 진짜 스킬 ID(60001 ~ 60004 등)를 그대로 이식해 줍니다.
            bullet.twrSkillID = this.twrSkillID;

            Enemy e = target.GetComponent<Enemy>();
            if (e != null && e.isStealth && canAttackStealth) e.OnDetected();
        }

        // 효과음 매니저 호출 (버그 수정된 인덱스 연동)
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
    }

    public void Deselect() => isSelected = false;

    /// <summary>
    /// ★ [인덱스 버그 완전 수정] 
    /// 데이터 시트의 실제 타워 ID 범위에 맞춰 사운드 매니저 인덱스를 100% 보정했습니다.
    /// 0: Purge (10000~10002) / 1: Quantum Pill (10005~10007) / 2: Interrupt (10008~10010)
    /// </summary>
    private int GetTowerTypeIndex()
    {
        if (towerID >= 10000 && towerID <= 10002) return 0; // Purge
        if (towerID >= 10005 && towerID <= 10007) return 1; // Quantum Pill
        if (towerID >= 10008 && towerID <= 10010) return 2; // Interrupt
        return 0;
    }
}