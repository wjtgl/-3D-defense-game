using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 장판 이펙트의 외형 크기와 범위 내 지속 슬로우를 관리합니다.
// 장판 데미지는 Bullet 착탄 시 1회만 발생하며, 장판은 슬로우만 반복 적용합니다.
public class AreaEffect : MonoBehaviour
{
    [Header("장판 외형 (선택)")]
    [Tooltip("크기 조절할 이펙트 루트. 비우면 자기 자신을 확대합니다.")]
    [SerializeField] private Transform visualRoot;
    [Tooltip("이펙트 원본의 지름(월드 단위). 원본 지름이 1이면 1로 설정")]
    [Min(0.01f)][SerializeField] private float baseVisualDiameter = 1f;

    [Header("장판 범위 및 지속 시간")]
    [Min(0f)][SerializeField] private float radius = 3f;
    [Min(0f)][SerializeField] private float duration = 3f;
    [Min(0.05f)][SerializeField] private float slowCheckInterval = 0.25f;
    [SerializeField] private int skillID = 60001;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = false;

    private bool configured;
    private Vector3 originalScale;
    private Coroutine lifetimeRoutine;
    private readonly HashSet<Enemy> detected = new HashSet<Enemy>();

    private void Awake()
    {
        if (visualRoot == null) visualRoot = transform;
        originalScale = visualRoot.localScale;
    }

    // Bullet.cs에서 타격 위치에 장판을 생성한 직후 호출합니다.
    public void Configure(float newRadius, float newDuration, int newSkillID)
    {
        radius = Mathf.Max(0f, newRadius);
        duration = Mathf.Max(0f, newDuration);
        skillID = newSkillID;
        configured = true;

        if (visualRoot == null) visualRoot = transform;
        float scaleFactor = radius * 2f / Mathf.Max(0.01f, baseVisualDiameter);
        // 기존 프리팹 비율을 유지하면서 X/Z 평면의 크기만 변경합니다.
        visualRoot.localScale = new Vector3(
            originalScale.x * scaleFactor,
            originalScale.y,
            originalScale.z * scaleFactor);

        if (lifetimeRoutine != null) StopCoroutine(lifetimeRoutine);
        lifetimeRoutine = StartCoroutine(AreaLifetime());

        if (showDebugLog)
            Debug.Log($"[AreaEffect] 반경={radius}, 지속={duration}초, SkillID={skillID}", this);
    }

    private IEnumerator Start()
    {
        // 독립 테스트 시 Inspector 값으로도 실행됩니다.
        yield return null;
        if (!configured) Configure(radius, duration, skillID);
    }

    private IEnumerator AreaLifetime()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            ApplySlowToEnemies();
            float delay = Mathf.Min(slowCheckInterval, duration - elapsed);
            yield return new WaitForSeconds(delay);
            elapsed += delay;
        }
        Destroy(gameObject);
    }

    private void ApplySlowToEnemies()
    {
        if (skillID <= 0 || radius <= 0f) return;

        Collider[] colliders = Physics.OverlapSphere(transform.position, radius);
        detected.Clear();
        foreach (Collider col in colliders)
        {
            if (col == null) continue;
            Enemy enemy = col.GetComponentInParent<Enemy>();
            if (enemy == null || enemy.IsDeadCheck() || !detected.Add(enemy)) continue;

            // 기존 Enemy.ApplySkillDebuff()에서 CSV 스킬 및 내성 판정 처리
            enemy.ApplySkillDebuff(skillID);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
