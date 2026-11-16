using System.Collections.Generic;
using UnityEngine;

// 일반 타워는 단일 피격, 장판 타워는 범위 데미지 1회 + AreaEffect 지속 슬로우
public class Bullet : MonoBehaviour
{
    private Transform target;
    private Vector3 targetLastPos;
    private float damage;
    private bool isArc;
    private bool hasHit;

    [HideInInspector] public int twrSkillID;

    [Header("비행 및 폭발 설정")]
    public float speed = 50f;
    [Min(0f)] public float explosionRadius = 0f;
    public float arcHeight = 5f;
    private float progress;
    private Vector3 startPos;

    [Header("장애물 설정")]
    public LayerMask obstacleMask;

    [Header("장판 이펙트 프리팹")]
    [Tooltip("AreaEffect.cs가 붙은 프리팹을 등록하세요. 이펙트가 없어도 기본 1회 공격은 됩니다.")]
    public GameObject areaEffectPrefab;
    [Min(0f)] public float areaEffectDuration = 3f;

    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    public void Seek(Transform newTarget, float newDamage, bool newIsArc)
    {
        target = newTarget;
        damage = newDamage;
        isArc = newIsArc;
        startPos = transform.position;
        progress = 0f;
        hasHit = false;
        targetLastPos = target != null ? target.position : transform.position;
    }

    private void Update()
    {
        if (hasHit) return;
        if (target != null) targetLastPos = target.position;

        if (isArc)
        {
            float distance = Vector3.Distance(startPos, targetLastPos);
            progress = distance <= 0.1f ? 1f : progress + Time.deltaTime * speed / distance;
            if (progress >= 1f)
            {
                transform.position = targetLastPos;
                HitTarget();
                return;
            }

            Vector3 next = Vector3.Lerp(startPos, targetLastPos, progress);
            next.y += Mathf.Sin(progress * Mathf.PI) * arcHeight;
            Vector3 direction = next - transform.position;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction);
            transform.position = next;
        }
        else
        {
            Vector3 direction = targetLastPos - transform.position;
            float step = speed * Time.deltaTime;
            if (direction.magnitude <= step)
            {
                if (direction.sqrMagnitude > 0.0001f &&
                    Physics.Raycast(transform.position, direction.normalized, direction.magnitude, obstacleMask))
                {
                    Destroy(gameObject);
                    return;
                }
                transform.position = targetLastPos;
                HitTarget();
                return;
            }

            if (Physics.Raycast(transform.position, direction.normalized, step + 0.1f, obstacleMask))
            {
                Destroy(gameObject);
                return;
            }
            transform.position += direction.normalized * step;
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void HitTarget()
    {
        if (hasHit) return;
        hasHit = true;
        hitEnemies.Clear();

        if (explosionRadius > 0f)
        {
            // 장판 공격은 착탄 순간 데미지를 1회 적용
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider col in colliders)
            {
                if (col == null) continue;
                Enemy enemy = col.GetComponentInParent<Enemy>();
                if (enemy != null) ApplyHit(enemy);
            }
            SpawnAreaEffect();
        }
        else if (target != null)
        {
            Enemy enemy = target.GetComponentInParent<Enemy>();
            if (enemy != null) ApplyHit(enemy);
        }
        Destroy(gameObject);
    }

    private void ApplyHit(Enemy enemy)
    {
        if (enemy == null || enemy.IsDeadCheck() || !hitEnemies.Add(enemy)) return;
        enemy.TakeDamage(damage, transform.position);
        if (!enemy.IsDeadCheck() && twrSkillID >= 60001)
            enemy.ApplySkillDebuff(twrSkillID);
    }

    private void SpawnAreaEffect()
    {
        if (areaEffectPrefab == null) return;

        GameObject effectObj = Instantiate(
            areaEffectPrefab, transform.position, Quaternion.identity);

        AreaEffect effect = effectObj.GetComponent<AreaEffect>();
        if (effect == null) effect = effectObj.AddComponent<AreaEffect>();

        // 충돌 반경과 보이는 장판 크기를 동일하게 설정
        effect.Configure(explosionRadius, areaEffectDuration, twrSkillID);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
