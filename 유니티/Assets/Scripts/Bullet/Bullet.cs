using UnityEngine;

public class Bullet : MonoBehaviour
{
    private Transform target;
    private Vector3 targetLastPos;
    private float damage;
    private bool isArc;

    // ★★★ [데이터 시트 연동 핵심 미싱링크 변수] ★★★
    // 이 총알을 쏜 포탑(Turret)이 들고 있던 TWR_Skill_ID (60001 ~ 60004)를 배달받는 슬롯입니다.
    [HideInInspector] public int twrSkillID;

    [Header("비행 및 폭발 설정")]
    public float speed = 50f;
    public float explosionRadius = 5f;
    public float arcHeight = 5.0f;
    private float progress = 0f;
    private Vector3 startPos;

    [Header("장애물 설정")]
    public LayerMask obstacleMask;

    public void Seek(Transform _target, float _damage, bool _isArc)
    {
        target = _target;
        damage = _damage;
        isArc = _isArc;
        startPos = transform.position;
        progress = 0f;
        if (target != null) targetLastPos = target.position;
    }

    void Update()
    {
        if (target != null) targetLastPos = target.position;

        if (isArc) // 포물선 비행 (3레벨용)
        {
            float distance = Vector3.Distance(startPos, targetLastPos);
            if (distance <= 0.1f) progress = 1.0f;
            else progress += Time.deltaTime * (speed / distance);

            if (progress >= 1.0f) { HitTarget(); return; }

            Vector3 currentPos = Vector3.Lerp(startPos, targetLastPos, progress);
            currentPos.y += Mathf.Sin(progress * Mathf.PI) * arcHeight;

            Vector3 moveDir = currentPos - transform.position;
            if (moveDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(moveDir);
            transform.position = currentPos;
        }
        else // 직선 비행
        {
            Vector3 dir = targetLastPos - transform.position;
            float distThisFrame = speed * Time.deltaTime;

            // 장애물에 막히면 투사체 제거
            if (Physics.Raycast(transform.position, dir.normalized, distThisFrame + 0.1f, obstacleMask))
            {
                Destroy(gameObject);
                return;
            }

            if (dir.magnitude <= distThisFrame) { HitTarget(); return; }
            transform.Translate(dir.normalized * distThisFrame, Space.World);
            transform.LookAt(targetLastPos);
        }
    }

    /// <summary>
    /// 목표지점에 도달하여 폭발 반경(explosionRadius) 내의 모든 적에게 데미지와 포탑별 디버프를 전파합니다.
    /// </summary>
    void HitTarget()
    {
        // 1. 총알 중심 반경 내의 모든 콜라이더(오브젝트)를 가상의 원 구체로 휩씁니다.
        Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);

        foreach (Collider col in colliders)
        {
            if (col.CompareTag("Enemy"))
            {
                Enemy enemy = col.GetComponent<Enemy>();
                if (enemy != null)
                {
                    // [청각/시각 연출 연동] 적에게 데미지를 입히는 기존 연산 실행
                    enemy.TakeDamage(damage, transform.position);

                    // ★★★ [이번 버그 해결의 핵심: 스킬 시트 실시간 연동] ★★★
                    // 총알이 이 포탑으로부터 배달받은 스킬 ID가 유효한 디버프 코드(60001 이상)라면,
                    // 범위 피해를 입은 적들에게 해당 스킬 디버프 시스템을 강제로 격발 주입합니다!
                    if (twrSkillID >= 60001)
                    {
                        enemy.ApplySkillDebuff(twrSkillID);
                    }
                }
            }
        }

        // 2. 물리 데미지 및 디버프 주사가 끝나면 총알 오브젝트 파괴
        Destroy(gameObject);
    }

    // 에디터 씬 창에서 폭발 반경(explosionRadius)의 크기를 하얀색 원선으로 미리 시각화해주는 개발자용 편의 함수
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}