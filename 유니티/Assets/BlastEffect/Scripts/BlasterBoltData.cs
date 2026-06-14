using UnityEngine;

/// <summary>
/// 블래스터 볼트의 모든 파라미터를 담는 ScriptableObject.
/// Project 창에서 우클릭 → Create → BlasterBolt → Bolt Data 로 생성.
/// </summary>
[CreateAssetMenu(menuName = "BlasterBolt/Bolt Data", fileName = "NewBoltData")]
public class BlasterBoltData : ScriptableObject
{
    [Header("── Projectile ──────────────────")]
    [Tooltip("볼트 이동 속도 (유닛/초)")]
    [Range(4f, 80f)] public float speed = 30f;

    [Tooltip("볼트 캡슐 메쉬의 Z 스케일 (길이)")]
    [Range(0.1f, 4f)] public float length = 0.8f;

    [Tooltip("볼트 캡슐 메쉬의 XY 스케일 (굵기)")]
    [Range(0.02f, 0.5f)] public float width = 0.08f;

    [Tooltip("최대 사거리. 초과 시 자동 반환")]
    [Range(5f, 200f)] public float maxRange = 60f;

    [Header("── Fire Rate ───────────────────")]
    [Tooltip("분당 발사 횟수 (RPM). 타워에서 오버라이드 가능")]
    [Range(30f, 1200f)] public float rpm = 300f;

    [Header("── Trail ───────────────────────")]
    [Tooltip("Trail Renderer 의 time (길이 체감)")]
    [Range(0.01f, 0.3f)] public float trailTime = 0.06f;

    [Tooltip("Trail 시작 굵기 배율 (볼트 width 기준)")]
    [Range(0.1f, 2f)] public float trailStartWidthMult = 1.2f;

    [Tooltip("Trail 끝 굵기 배율")]
    [Range(0f, 1f)] public float trailEndWidthMult = 0f;

    [Header("── Glow / Emission ─────────────")]
    [Tooltip("Emission 강도 배율 (HDR 컬러에 곱함)")]
    [Range(1f, 20f)] public float emissionIntensity = 8f;

    [Tooltip("앞쪽 플레어 라이트 범위")]
    [Range(0f, 6f)] public float flareRange = 2f;

    [Tooltip("앞쪽 플레어 라이트 강도")]
    [Range(0f, 4f)] public float flareIntensity = 1.5f;

    [Header("── Color ────────────────────────")]
    [Tooltip("볼트 메쉬 코어 색상 (HDR)")]
    [ColorUsage(true, true)] public Color coreColor = new Color(4f, 4f, 4f, 1f);

    [Tooltip("글로우 / 발광 색상 (HDR)")]
    [ColorUsage(true, true)] public Color glowColor = new Color(0f, 3f, 5f, 1f);

    [Tooltip("Trail 색상 (HDR)")]
    [ColorUsage(true, true)] public Color trailColor = new Color(0f, 1.5f, 3f, 1f);

    [Tooltip("플레어 포인트 라이트 색상")]
    public Color flareColor = new Color(0.2f, 0.85f, 1f, 1f);

    [Header("── Impact ───────────────────────")]
    [Tooltip("★ 피격 이펙트 설정 에셋 (BlasterImpactData)")]
    public BlasterImpactData impactData;

    [Tooltip("충돌 감지 레이어 마스크")]
    public LayerMask hitLayers = ~0;
}