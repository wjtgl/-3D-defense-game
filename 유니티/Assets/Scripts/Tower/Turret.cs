using UnityEngine;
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

    [Header("애니메이션 설정")]
    public Animator anim;

    private bool isSpawning = true;

    public float spawnDuration = 1.0f;

    [Header("보스 스킬 및 상태이상 제어")]
    public bool isLockedDown = false;

    private bool isTowerStunned = false;
    private float stunTimer = 0f;

    // BuildManager에서 업그레이드 가능 여부 확인
    public bool CanUpgrade =>
        !isLockedDown && !isTowerStunned;

    private RangeIndicator rangeIndicator;
    private bool isSelected = false;
    private LayerMask obstacleMask;
    private bool hasFiveAnimations = false;

    void Start()
    {
        obstacleMask = LayerMask.GetMask("Obstacle");

        if (anim == null)
            anim = GetComponent<Animator>();

        hasFiveAnimations =
            towerID >= 10005 && towerID <= 10007;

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

        InvokeRepeating(nameof(UpdateTarget), 0f, 0.2f);
        CreateRangeIndicator();
    }

    private IEnumerator SpawnRoutine()
    {
        isSpawning = true;
        target = null;

        yield return new WaitForSeconds(spawnDuration);

        if (anim != null)
        {
            anim.SetBool("Spawn", false);

            if (hasFiveAnimations)
                anim.SetBool("Activate", true);
        }

        isSpawning = false;
    }

    void CreateRangeIndicator()
    {
        GameObject indicatorObj =
            new GameObject("RangeIndicator");

        indicatorObj.transform.position = transform.position;
        indicatorObj.transform.SetParent(transform);

        rangeIndicator =
            indicatorObj.AddComponent<RangeIndicator>();

        rangeIndicator.obstacleMask =
            LayerMask.GetMask("Obstacle");

        rangeIndicator.groundMask =
            LayerMask.GetMask("Ground");

        indicatorObj.SetActive(false);
    }

    public void UpdateTowerStats(int id)
    {
        towerID = id;

        hasFiveAnimations =
            towerID >= 10005 && towerID <= 10007;

        if (DataManager.instance == null)
            return;

        TowerData data =
            DataManager.instance.towerTable.Find(
                x => x.ID == id
            );

        if (data == null)
            return;

        towerName = data.Tower_Name;
        currentLevel = data.Level;
        damage = data.Damage;
        range = data.Range;
        fireRate = data.Attack_Speed;
        twrSkillID = data.TWR_Skill_ID;

        if (towerID == 10000 || towerID == 10001)
        {
            canAttackStealth = false;
            canAttackAir = false;
            isArcAttack = false;
        }
        else if (towerID == 10002)
        {
            canAttackStealth = true;
            canAttackAir = true;
            isArcAttack = false;
        }
        else if (towerID >= 10005 && towerID <= 10007)
        {
            canAttackStealth = currentLevel >= 3;
            canAttackAir = false;
            isArcAttack = currentLevel == 3;
        }
        else if (towerID == 10008 || towerID == 10009)
        {
            canAttackStealth = false;
            canAttackAir = false;
            isArcAttack = false;
        }
        else if (towerID == 10010)
        {
            canAttackStealth = true;
            canAttackAir = true;
            isArcAttack = false;
        }
    }

    void UpdateTarget()
    {
        if (isSpawning || isLockedDown || isTowerStunned)
        {
            target = null;
            return;
        }

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemyObj in enemies)
        {
            Enemy enemy = enemyObj.GetComponent<Enemy>();

            if (enemy == null)
                continue;

            if (enemy.isStealth && !canAttackStealth)
                continue;

            if (enemy.isAir && !canAttackAir)
                continue;

            float dist = Vector3.Distance(
                transform.position,
                enemyObj.transform.position
            );

            if (dist > range)
                continue;

            Vector3 shootOrigin = firePoint != null
                ? firePoint.position
                : transform.position + Vector3.up * 0.5f;

            Vector3 enemyCenter =
                enemyObj.transform.position +
                Vector3.up * 0.5f;

            Vector3 dirToEnemy =
                (enemyCenter - shootOrigin).normalized;

            float distToEnemy = Vector3.Distance(
                shootOrigin,
                enemyCenter
            );

            if (Physics.Raycast(
                shootOrigin,
                dirToEnemy,
                distToEnemy,
                obstacleMask))
            {
                continue;
            }

            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearestEnemy = enemyObj;
            }
        }

        target = nearestEnemy != null
            ? nearestEnemy.transform
            : null;
    }

    void Update()
    {
        // F·X 입력은 TurretControlSystem에서만 처리합니다.

        if (isSpawning)
            return;

        if (isLockedDown || isTowerStunned)
        {
            if (anim != null && hasFiveAnimations)
            {
                anim.SetBool("Deactivate", true);
                anim.SetBool("Activate", false);
                anim.SetBool("Attack", false);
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
                }
            }

            return;
        }
        else
        {
            if (anim != null &&
                hasFiveAnimations &&
                !anim.GetBool("Attack"))
            {
                anim.SetBool("Deactivate", false);
                anim.SetBool("Activate", true);
            }
        }

        if (target == null)
        {
            if (anim != null)
                anim.SetBool("Attack", false);

            return;
        }

        // 공격 타이밍에만 조준 및 발사
        if (fireCountdown <= 0f)
        {
            RotateTowardsTarget();
            Shoot();
            fireCountdown = 1f / fireRate;
        }

        fireCountdown -= Time.deltaTime;
    }

    void Shoot()
    {
        if (GetComponent<BlasterTower>() != null)
            return;

        if (bulletPrefab == null || firePoint == null)
            return;

        if (anim != null)
        {
            anim.SetBool("Attack", true);
            StartCoroutine(ResetAttackBool());
        }

        GameObject bulletObj = Instantiate(
            bulletPrefab,
            firePoint.position,
            firePoint.rotation
        );

        Bullet bullet = bulletObj.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.Seek(
                target,
                damage * CheatManager.TowerDamageMultiplier,
                isArcAttack
            );

            bullet.twrSkillID = twrSkillID;

            if (towerID >= 10005 && towerID <= 10007)
                bullet.explosionRadius = 5f;
            else
                bullet.explosionRadius = 0f;

            Enemy enemy = target.GetComponent<Enemy>();

            if (enemy != null &&
                enemy.isStealth &&
                canAttackStealth)
            {
                enemy.OnDetected();
            }
        }

        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayAttackSFX(
                GetTowerTypeIndex()
            );
        }
    }

    private IEnumerator ResetAttackBool()
    {
        yield return new WaitForSeconds(0.1f);

        if (anim != null)
            anim.SetBool("Attack", false);
    }

    void RotateTowardsTarget()
    {
        if (partToRotate == null || target == null)
            return;

        Vector3 dir = target.position - transform.position;
        dir.y = 0f;

        if (dir == Vector3.zero)
            return;

        Quaternion lookRot = Quaternion.LookRotation(dir);
        partToRotate.rotation = lookRot;
    }

    void OnMouseDown()
    {
        foreach (Turret turret in FindObjectsByType<Turret>(
            FindObjectsSortMode.None))
        {
            turret.Deselect();
        }

        isSelected = true;

        if (TowerInterface.Instance != null)
        {
            TowerInterface.Instance.OpenUI(this);
        }
        else
        {
            TowerInterface ui =
                FindFirstObjectByType<TowerInterface>();

            if (ui != null)
                ui.OpenUI(this);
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
        if (rangeIndicator == null)
            return;

        rangeIndicator.gameObject.SetActive(show);

        if (show)
            rangeIndicator.SetRange(range);
    }

    private int GetTowerTypeIndex()
    {
        if (towerID >= 10000 && towerID <= 10002)
            return 0;

        if (towerID >= 10005 && towerID <= 10007)
            return 1;

        if (towerID >= 10008 && towerID <= 10010)
            return 2;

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

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            foreach (Material material in renderer.materials)
            {
                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", Color.red);
            }
        }
    }
}