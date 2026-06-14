using UnityEngine;

/// <summary>
/// 피격 임팩트 이펙트의 모든 파라미터.
/// Project 창 우클릭 → Create → BlasterBolt → Impact Data 로 생성.
/// </summary>
[CreateAssetMenu(menuName = "BlasterBolt/Impact Data", fileName = "NewImpactData")]
public class BlasterImpactData : ScriptableObject
{
    [Header("── 파티클 수 & 속도 ──────────────────")]
    [Tooltip("한 번 터질 때 나오는 파티클 수")]
    [Range(10, 150)] public int particleCount = 50;

    [Tooltip("파편이 퍼지는 최대 거리 (유닛) ← 이걸로 범위 조절")]
    [Range(0.2f, 100f)] public float burstDistance = 1.5f;

    [Tooltip("파티클 최소 속도")]
    [Range(0.5f, 20f)] public float minSpeed = 2f;

    [Tooltip("파티클 최대 속도")]
    [Range(1f, 40f)] public float maxSpeed = 8f;

    [Tooltip("파티클 수명 (초)")]
    [Range(0.1f, 2f)] public float lifetime = 0.5f;

    [Header("── 크기 ────────────────────────────")]
    [Tooltip("파티클 최소 크기")]
    [Range(0.01f, 0.3f)] public float minSize = 0.03f;

    [Tooltip("파티클 최대 크기")]
    [Range(0.01f, 0.5f)] public float maxSize = 0.09f;

    [Header("── 색상 ────────────────────────────")]
    [Tooltip("볼트의 glowColor를 임팩트에도 그대로 사용할지 여부")]
    public bool inheritBoltColor = true;

    [Tooltip("inheritBoltColor = false 일 때 사용할 임팩트 전용 색상 (HDR)")]
    [ColorUsage(true, true)] public Color impactColor = new Color(5f, 2f, 0f, 1f); // 주황색 HDR

    [Tooltip("파티클 색상 그라디언트 (시작 → 끝 페이드)")]
    public Gradient colorOverLifetime = DefaultGradient();

    [Header("── 플래시 라이트 ─────────────────────")]
    [Tooltip("충돌 순간 번쩍이는 포인트 라이트 강도")]
    [Range(0f, 10f)] public float flashIntensity = 4f;

    [Tooltip("플래시 라이트 범위")]
    [Range(0f, 10f)] public float flashRange = 3f;

    [Tooltip("플래시 지속 시간 (초)")]
    [Range(0f, 0.3f)] public float flashDuration = 0.08f;

    [Header("── 중앙 플레어 ──────────────────────")]
    [Tooltip("충돌 지점에 생기는 중앙 빛 크기 배율")]
    [Range(0f, 3f)] public float coreFlareScale = 1f;

    // 기본 그라디언트 (흰→컬러→투명)
    private static Gradient DefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white,  0.0f),
                new GradientColorKey(new Color(1f, 0.5f, 0f), 0.4f),
                new GradientColorKey(new Color(1f, 0.2f, 0f), 1.0f),
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0.0f),
                new GradientAlphaKey(0.6f, 0.5f),
                new GradientAlphaKey(0f, 1.0f),
            }
        );
        return g;
    }
}
