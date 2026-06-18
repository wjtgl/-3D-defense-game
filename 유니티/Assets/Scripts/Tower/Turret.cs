using UnityEngine;
using System.Collections.Generic;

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

    // ── ★ [보스 시스템 및 상태이상용 변수 슬롯] ──
    [Header("보스 스킬 및 상태이상 제어")]
    public bool isLockedDown = false;      // LOCKBIT 보스에 의해 영구 봉쇄되었는가?
    private bool isTowerStunned = false;   // MALLOX 보스에 의해 일시 EMP 정지되었는가?
    private float stunTimer = 0f;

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

    /// <summary>
    /// ★ [기획서 사양 대수정 마스터 피스]
    /// CSV에서 받아온 ID에 따라 타워의 기믹 특징을 완전 오버라이드 정렬합니다.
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
            this.twrSkillID = data.TWR_Skill_ID;

            // ─── 유형 1: Purge 계열 ───
           if (towerID == 10000 || towerID == 10001) // 1, 2레벨: 단일 공격 
            {
                canAttackStealth = false; canAttackAir = false; isArcAttack = false;
            }
            else if (towerID == 10002) // 3레벨: 단일 연사 공격 
            {
                canAttackStealth = true; canAttackAir = true; isArcAttack = false;
            }
            // ─── 유형 2: Quantum Pill 계열 (10005 ~ 10007) ───
           else if (towerID >= 10005 && towerID <= 10007) // 전 레벨 범위 공격 
            {
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = false; // 퀀텀 필은 지상전 특화 범위 타격
                isArcAttack = (currentLevel == 3); // 3레벨에서 곡사 포물선 비행 형태 테이밍 
            }
            // ─── 유형 3: Interrupt 계열 ───
            else if (towerID == 10008 || towerID == 10009) // 1, 2레벨: 단일 공격 
            {
                canAttackStealth = false; canAttackAir = false; isArcAttack = false;
            }
            else if (towerID == 10010) // 3레벨: 초고속 연사 공격 
            {
                canAttackStealth = true; canAttackAir = true; isArcAttack = false;
            }
        }
    }

    void UpdateTarget()
    {
        // 보스 기믹(봉쇄 또는 기절) 발동 시 시야 탐색 즉시 셧다운
        if (isLockedDown || isTowerStunned)
        {
            target = null;
            return;
        }

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemyObj in enemies)
        {
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if (enemy == null) continue;

            if (enemy.isStealth && !canAttackStealth) continue;
            if (enemy.isAir && !canAttackAir) continue;

            float dist = Vector3.Distance(transform.position, enemyObj.transform.position);
            if (dist > range) continue;

            // 장애물 Raycast 체크
            Vector3 shootOrigin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 0.5f;
            Vector3 enemyCenter = enemyObj.transform.position + Vector3.up * 0.5f;
            Vector3 dirToEnemy = (enemyCenter - shootOrigin).normalized;
            float distToEnemy = Vector3.Distance(shootOrigin, enemyCenter);

            if (Physics.Raycast(shootOrigin, dirToEnemy, distToEnemy, obstacleMask))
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
        // ★ [보스 제어권 강제 오버라이드 락]
        // 해킹으로 영구 봉쇄되었거나 EMP 충격을 받았을 경우 작동을 동결 정지시킵니다.
        if (isLockedDown || isTowerStunned)
        {
            if (isTowerStunned)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f) isTowerStunned = false;
            }
            return;
        }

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

    /// <summary>
    /// ★ [기획서 전격 반영 사격 통제 부서]
    /// ID 스펙에 맞춰 총알의 사격 파라미터(단일/범위 반경 오버라이딩)를 세팅하여 발사합니다.
    /// </summary>
    void Shoot()
    {
        if (GetComponent<BlasterTower>() != null) return;
        if (bulletPrefab == null || firePoint == null) return;

        GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            // 1. 직선 비행(직사) 또는 포물선(곡사) 물리 주사 연동
            bullet.Seek(target, damage, isArcAttack);
            bullet.twrSkillID = this.twrSkillID;

            // 2. ★ [ID별 공격 유형 매커니즘 스위칭 인계 제어] ★
            // Quantum Pill 라인(10005~10007)은 스플래시 폭발 반경(5m)을 부여하며, 
            // 그 외 단일 공격 포탑들은 폭발 반경을 0으로 강제 세팅하여 단 한 마리만 저격하도록 만듭니다!
            if (towerID >= 10005 && towerID <= 10007)
            {
                bullet.explosionRadius = 5f; // 기획: 퀀텀 필은 범위 공격 
            }
            else
            {
                bullet.explosionRadius = 0f; // 기획: 퍼지 및 인터럽트 1, 2, 3레벨은 모두 정밀 단일 타겟 저격 
            }

            // 은신 유닛 탐지 사양 충족 시 적의 은신을 강제로 발각 연출 처리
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
        if (show) rangeIndicator.SetRange(range);
    }

    private int GetTowerTypeIndex()
    {
        if (towerID >= 10000 && towerID <= 10002) return 0;
        if (towerID >= 10005 && towerID <= 10007) return 1;
        if (towerID >= 10008 && towerID <= 10010) return 2;
        return 0;
    }

    // ── ★ [외중 인터페이스 보스 스킬 수신 센서 함수 2종] ──
    /// <summary>
    /// MALLOX 보스의 광역 전자기 펄스(EMP) 스턴을 수신받아 포탑의 회로를 3초간 다운시키는 함수
    /// </summary>
    public void ApplyTowerStun(float duration)
    {
        isTowerStunned = true;
        stunTimer = duration;
        target = null; // 타겟 유실 처리
        Debug.Log($"<color=yellow>[타워 회로 먹통]</color> 중간보스 공격으로 인해 {gameObject.name}이 {duration}초간 스턴 상태가 되었습니다.");
    }

    /// <summary>
    /// LOCKBIT 보스의 락다운 커널 공격을 수신받아 판매 전까지 영구 사격 통제를 실행하는 함수
    /// </summary>
    public void ApplyPermanentLockdown()
    {
        isLockedDown = true;
        target = null;

        // 시각적으로 봉쇄 상태임을 강조하기 위해 메쉬 색상을 적색조 오버레이 처리합니다.
        Renderer[] rends = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in rends)
        {
            foreach (Material m in r.materials)
            {
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.red);
            }
        }
    }
}