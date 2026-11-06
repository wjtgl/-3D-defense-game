using UnityEngine;
using System.Collections.Generic;
using System.Collections;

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

    // ── ★ [애니메이션 및 스폰 상태 제어] ──
    [Header("애니메이션 설정")]
    public Animator anim;
    private bool isSpawning = true;
    public float spawnDuration = 1.0f; // 스폰 애니메이션 길이에 맞춰 조절

    // ── ★ [보스 시스템 및 상태이상용 변수 슬롯] ──
    [Header("보스 스킬 및 상태이상 제어")]
    public bool isLockedDown = false;      // LOCKBIT 보스에 의해 영구 봉쇄되었는가?
    private bool isTowerStunned = false;   // MALLOX 보스에 의해 일시 EMP 정지되었는가?
    private float stunTimer = 0f;

    [Header("사거리 인디케이터")]
    private RangeIndicator rangeIndicator;

    private bool isSelected = false;
    private LayerMask obstacleMask;

    // 타워 타입별 애니메이션 모드 판별용 (true: 5개 애니메이션, false: 3개 애니메이션)
    private bool hasFiveAnimations = false;

    void Start()
    {
        obstacleMask = LayerMask.GetMask("Obstacle");

        if (anim == null) anim = GetComponent<Animator>();

        // 타워 ID에 따른 애니메이션 타입 설정
        // Quantum_pill 계열 (10005 ~ 10007)은 5개 애니메이션 보유
        hasFiveAnimations = (towerID >= 10005 && towerID <= 10007);

        // ★ 최초 소환 시 애니메이션 초기화 (Spawn -> Idle 상태 진입)
        if (anim != null)
        {
            anim.SetBool("Spawn", true);
            if (hasFiveAnimations)
            {
                anim.SetBool("Activate", false);
                anim.SetBool("Deactivate", false);
                anim.SetBool("Attack", false);
            }
        }

        StartCoroutine(SpawnRoutine());

        InvokeRepeating("UpdateTarget", 0f, 0.2f);
        CreateRangeIndicator();
    }

    // 소환 연출 동안 공격을 대기하는 코루틴
    private IEnumerator SpawnRoutine()
    {
        isSpawning = true;
        target = null;

        yield return new WaitForSeconds(spawnDuration);

        // 스폰 완료 후 Spawn 꺼주기 (Idle 진입)
        if (anim != null)
        {
            anim.SetBool("Spawn", false);
            if (hasFiveAnimations)
            {
                anim.SetBool("Activate", true); // 스폰 끝나면 Activate 상태로 전환
            }
        }

        isSpawning = false; // 정상 가동 시작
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

        // ID 변경에 따라 애니메이션 모드 재확인
        hasFiveAnimations = (towerID >= 10005 && towerID <= 10007);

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

            if (towerID == 10000 || towerID == 10001)
            {
                canAttackStealth = false; canAttackAir = false; isArcAttack = false;
            }
            else if (towerID == 10002)
            {
                canAttackStealth = true; canAttackAir = true; isArcAttack = false;
            }
            else if (towerID >= 10005 && towerID <= 10007)
            {
                canAttackStealth = (currentLevel >= 3);
                canAttackAir = false;
                isArcAttack = (currentLevel == 3);
            }
            else if (towerID == 10008 || towerID == 10009)
            {
                canAttackStealth = false; canAttackAir = false; isArcAttack = false;
            }
            else if (towerID == 10010)
            {
                canAttackStealth = true; canAttackAir = true; isArcAttack = false;
            }
        }
    }

    void UpdateTarget()
    {
        if (isSpawning || isLockedDown || isTowerStunned)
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

            Vector3 shootOrigin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 0.5f;
            Vector3 enemyCenter = enemyObj.transform.position + Vector3.up * 0.5f;
            Vector3 dirToEnemy = (enemyCenter - shootOrigin).normalized;
            float distToEnemy = Vector3.Distance(shootOrigin, enemyCenter);

            if (Physics.Raycast(shootOrigin, dirToEnemy, distToEnemy, obstacleMask))
                continue;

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
            if (Input.GetKeyDown(KeyCode.F) && !isLockedDown && !isTowerStunned)
                BuildManager.instance.UpgradeTurret(parentNode, this);

            if (Input.GetKeyDown(KeyCode.X))
                BuildManager.instance.SellTurret(parentNode, this);
        }

        if (isSpawning) return;

        // 보스 제어권 락 (스턴 또는 영구 봉쇄) -> Deactivate 실행
        if (isLockedDown || isTowerStunned)
        {
            if (anim != null)
            {
                if (hasFiveAnimations)
                {
                    anim.SetBool("Deactivate", true);
                    anim.SetBool("Activate", false);
                    anim.SetBool("Attack", false);
                }
            }

            if (isTowerStunned)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                {
                    isTowerStunned = false;

                    if (anim != null && hasFiveAnimations)
                    {
                        anim.SetBool("Deactivate", false);
                        anim.SetBool("Activate", true);
                    }
                    Debug.Log($"<color=green>[타워 회로 복구]</color> {gameObject.name}의 스턴이 해제되었습니다.");
                }
            }
            return;
        }
        else
        {
            if (anim != null && hasFiveAnimations && !anim.GetBool("Attack"))
            {
                anim.SetBool("Deactivate", false);
                anim.SetBool("Activate", true);
            }
        }

        if (target == null)
        {
            if (anim != null)
            {
                anim.SetBool("Attack", false);
            }
            return;
        }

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
        if (GetComponent<BlasterTower>() != null) return;
        if (bulletPrefab == null || firePoint == null) return;

        if (anim != null)
        {
            anim.SetBool("Attack", true);
            // Attack 중복 발동 방지를 위해 코루틴으로 잠시 후 해제하거나 트리거 대용 처리
            StartCoroutine(ResetAttackBool());
        }

        GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.Seek(target, damage, isArcAttack);
            bullet.twrSkillID = this.twrSkillID;

            if (towerID >= 10005 && towerID <= 10007)
                bullet.explosionRadius = 5f;
            else
                bullet.explosionRadius = 0f;

            Enemy e = target.GetComponent<Enemy>();
            if (e != null && e.isStealth && canAttackStealth) e.OnDetected();
        }

        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayAttackSFX(GetTowerTypeIndex());
    }

    private IEnumerator ResetAttackBool()
    {
        // 공격 애니메이션이 재생될 짧은 시간 대기 후 Attack 해제 (필요시 조절)
        yield return new WaitForSeconds(0.1f);
        if (anim != null)
        {
            anim.SetBool("Attack", false);
        }
    }

    void RotateTowardsTarget()
    {
        if (partToRotate == null) return;

        Vector3 dir = target.position - transform.position;
        if (dir == Vector3.zero) return;

        Quaternion lookRot = Quaternion.LookRotation(dir);
        partToRotate.rotation = Quaternion.Slerp(partToRotate.rotation, lookRot, Time.deltaTime * 10f);
    }

    void OnMouseDown()
    {
        foreach (Turret t in FindObjectsByType<Turret>(FindObjectsSortMode.None))
            t.Deselect();

        isSelected = true;

        if (TowerInterface.Instance != null)
        {
            TowerInterface.Instance.OpenUI(this);
        }
        else
        {
            TowerInterface ui = FindFirstObjectByType<TowerInterface>();
            if (ui != null)
            {
                ui.OpenUI(this);
            }
        }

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

    public void ApplyTowerStun(float duration)
    {
        isTowerStunned = true;
        stunTimer = duration;
        target = null;

        if (anim != null && hasFiveAnimations)
        {
            anim.SetBool("Deactivate", true);
            anim.SetBool("Activate", false);
            anim.SetBool("Attack", false);
        }

        Debug.Log($"<color=yellow>[타워 회로 먹통]</color> {gameObject.name}이 {duration}초간 스턴 상태가 되었습니다.");
    }

    public void ApplyPermanentLockdown()
    {
        isLockedDown = true;
        target = null;

        if (anim != null && hasFiveAnimations)
        {
            anim.SetBool("Deactivate", true);
            anim.SetBool("Activate", false);
            anim.SetBool("Attack", false);
        }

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