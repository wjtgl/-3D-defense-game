using UnityEngine;

/// <summary>
/// 타워 디펜스 타워 컴포넌트.
/// BlasterBoltData 의 RPM 에 따라 볼트를 자동 발사합니다.
/// 타겟을 할당하면 추적, 없으면 transform.forward 방향으로 고정 발사.
/// </summary>
public class BlasterTower : MonoBehaviour
{
    [Header("── 데이터 ──────────────────────────")]
    [Tooltip("사용할 볼트 설정 에셋")]
    public BlasterBoltData boltData;

    [Header("── 발사 지점 ─────────────────────────")]
    [Tooltip("볼트가 생성될 위치 (Muzzle). 없으면 타워 자신의 위치 사용")]
    public Transform muzzle;

    // ── 타겟팅 ──────────────────────────────────────────
    [Header("── 타겟팅 ──────────────────────────")]
    public Transform target;
    public Transform turretHead;
    [Range(30f, 720f)] public float rotateSpeed = 180f;
    [Range(1f, 100f)] public float attackRange = 20f;

    [Header("── RPM 오버라이드 ─────────────────────")]
    [Tooltip("켜면 아래 rpm 값을 BoltData 대신 사용")]
    public bool overrideRPM = false;
    [Range(30f, 1200f)] public float rpm = 300f;

    private void Start()
    {
        InvokeRepeating("UpdateTarget", 0f, 0.2f);
    }

    private void UpdateTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemyObj in enemies)
        {
            float dist = Vector3.Distance(transform.position, enemyObj.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                nearestEnemy = enemyObj;
            }
        }

        if (nearestEnemy != null && shortestDistance <= attackRange)
            target = nearestEnemy.transform;
        else
            target = null;
    }

    // ── 내부 타이머 ──────────────────────────────────────
    private float _fireTimer;
    private float FireInterval => 60f / (overrideRPM ? rpm : (boltData != null ? boltData.rpm : 300f));

    // ── 풀 참조 ───────────────────────────────────────────
    private BlasterBoltPool Pool => BlasterBoltPool.Instance;

    // ── Update ───────────────────────────────────────────
    private void Update()
    {
        if (boltData == null || Pool == null) return;

        bool canFire = HasValidTarget();

        // 포신 회전
        if (canFire && turretHead != null)
            RotateTurret();

        // 발사 타이머
        _fireTimer += Time.deltaTime;
        if (_fireTimer >= FireInterval)
        {
            _fireTimer -= FireInterval;
            if (canFire) Fire();
        }
    }

    // ── 타겟 유효성 ──────────────────────────────────────
    private bool HasValidTarget()
    {
        if (target == null) return false;
        return Vector3.Distance(transform.position, target.position) <= attackRange;
    }

    // ── 포신 회전 ────────────────────────────────────────
    private void RotateTurret()
    {
        Vector3 dir = (target.position - turretHead.position).normalized;
        if (dir == Vector3.zero) return;

        Quaternion desired = Quaternion.LookRotation(dir);
        turretHead.rotation = Quaternion.RotateTowards(
            turretHead.rotation, desired, rotateSpeed * Time.deltaTime);
    }

    // ── 발사 ─────────────────────────────────────────────
    private void Fire()
    {
        Transform spawnPoint = muzzle != null ? muzzle : transform;
        Vector3 direction = target != null
                                 ? (target.position - spawnPoint.position).normalized
                                 : spawnPoint.forward;

        BlasterBolt bolt = Pool.Get();
        bolt.Launch(spawnPoint.position, direction, boltData);
    }

    /// <summary>외부에서 타겟을 설정합니다 (적 생성 시 호출).</summary>
    public void SetTarget(Transform newTarget) => target = newTarget;

    /// <summary>타겟을 해제합니다.</summary>
    public void ClearTarget() => target = null;

    // ── Gizmo ────────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (target != null)
        {
            Gizmos.color = Color.yellow;
            Transform sp = muzzle != null ? muzzle : transform;
            Gizmos.DrawLine(sp.position, target.position);
        }
    }
#endif
}