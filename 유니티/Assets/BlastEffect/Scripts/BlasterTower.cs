using UnityEngine;

public class BlasterTower : MonoBehaviour
{
    [Header("── 데이터 ──────────────────────────")]
    public BlasterBoltData boltData;

    [Header("── 발사 지점 ─────────────────────────")]
    public Transform muzzle;

    [Header("── 타겟팅 ──────────────────────────")]
    public Transform target;
    public Transform turretHead;
    [Range(30f, 720f)] public float rotateSpeed = 180f;
    [Range(1f, 100f)] public float attackRange = 20f;

    [Header("── 발사 모드 ─────────────────────────")]
    [Tooltip("켜면 자동 연사, 끄면 FireOnce()로 한 발씩")]
    public bool autoFire = false;

    [Header("── RPM 오버라이드 ─────────────────────")]
    public bool overrideRPM = false;
    [Range(30f, 1200f)] public float rpm = 300f;

    private float _fireTimer;
    private float FireInterval => 60f / (overrideRPM ? rpm : (boltData != null ? boltData.rpm : 300f));
    private BlasterBoltPool Pool => BlasterBoltPool.Instance;

    private void Update()
    {
        if (boltData == null || Pool == null) return;

        // 포신 회전은 항상
        if (target != null && turretHead != null)
            RotateTurret();

        // 자동 연사 모드일 때만 타이머로 발사
        if (autoFire && HasValidTarget())
        {
            _fireTimer += Time.deltaTime;
            if (_fireTimer >= FireInterval)
            {
                _fireTimer -= FireInterval;
                Fire();
            }
        }
    }

    /// <summary>
    /// 버튼 또는 외부에서 호출 → 한 발 발사
    /// </summary>
    public void FireOnce()
    {
        if (boltData == null || Pool == null) return;
        if (!HasValidTarget()) return;
        Fire();
    }

    private bool HasValidTarget()
    {
        if (target == null) return false;
        return Vector3.Distance(transform.position, target.position) <= attackRange;
    }

    private void RotateTurret()
    {
        Vector3 dir = (target.position - turretHead.position).normalized;
        if (dir == Vector3.zero) return;
        Quaternion desired = Quaternion.LookRotation(dir);
        turretHead.rotation = Quaternion.RotateTowards(
            turretHead.rotation, desired, rotateSpeed * Time.deltaTime);
    }

    private void Fire()
    {
        Transform spawnPoint = muzzle != null ? muzzle : transform;
        Vector3 direction = target != null
            ? (target.position - spawnPoint.position).normalized
            : spawnPoint.forward;

        BlasterBolt bolt = Pool.Get();
        bolt.Launch(spawnPoint.position, direction, boltData);
    }

    public void SetTarget(Transform newTarget) => target = newTarget;
    public void ClearTarget() => target = null;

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