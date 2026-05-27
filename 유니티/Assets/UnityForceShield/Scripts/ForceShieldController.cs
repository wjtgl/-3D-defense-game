using UnityEngine;

/// <summary>
/// ForceShieldController — 고성능 최적화 버전 Unity 포팅 스크립트.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class ForceShieldController : MonoBehaviour
{
    [Header("Shield State")]
    [Range(0f, 1f)]
    public float life = 1f;
    public float revealSpeed = 3f;
    public float hitDamage = 10f;   // 충돌당 깎일 체력량 (%)

    [Header("Presets")]
    public ShieldPreset preset = ShieldPreset.Default;

    private const int MAX_HITS = 6;
    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS];
    private int hitIndex = 0;

    private Material mat;
    private float revealProgress = 1f;   // 1 = 숨김, 0 = 완전히 활성화
    private bool isVisible = false;

    // 프로퍼티 ID 고정 캐싱
    private static readonly int ID_Life = Shader.PropertyToID("_Life");
    private static readonly int ID_Reveal = Shader.PropertyToID("_Reveal");
    private static readonly int ID_HitPos = Shader.PropertyToID("_HitPos");
    private static readonly int ID_HitTime = Shader.PropertyToID("_HitTime");

    public enum ShieldPreset { Default, Droideka }

    void Awake()
    {
        mat = GetComponent<MeshRenderer>().material;

        // 버퍼 초기값 (시간을 매우 과거로 밀어서 충돌 비활성화 상태 유지)
        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0, 1.8f, 0, 0);
            hitTimes[i] = -999f;
        }

        ApplyPreset(preset);
        ApplyHitBuffer();
    }

    void Update()
    {
        // ── 디졸브 스캔 애니메이션 보간 연산 ───────────────────────────────────
        float target = isVisible ? 1f : 0f; // 셰이더 리팩토링 버전에 맞춰 1=풀 오픈, 0=숨김 스케일 매핑
        revealProgress = Mathf.Lerp(revealProgress, target, 1f - Mathf.Exp(-revealSpeed * Time.deltaTime));

        if (isVisible && revealProgress > 0.995f) revealProgress = 1f;
        if (!isVisible && revealProgress < 0.005f) revealProgress = 0f;

        mat.SetFloat(ID_Life, life);
        mat.SetFloat(ID_Reveal, revealProgress);

        // 완전히 투명해지면 렌더러 자체를 꺼서 비디오 램/드로우콜 추가 확보 성능 최적화
        GetComponent<MeshRenderer>().enabled = revealProgress > 0f;
    }

    public void Activate() => isVisible = true;
    public void Deactivate() => isVisible = false;

    public void RegisterHit(Vector3 worldPosition)
    {
        if (mat == null) return;

        // 충돌 세계 좌표를 보호막 로컬 공간 좌표로 즉시 정밀 맵 변환
        Vector3 localPos = transform.InverseTransformPoint(worldPosition);

        int idx = hitIndex % MAX_HITS;
        hitIndex++;

        hitPositions[idx] = new Vector4(localPos.x, localPos.y, localPos.z, 0f);
        // Time.time으로 매끄러운 런타임 타임라인 획득 연동 고정
        hitTimes[idx] = Time.time;

        ApplyHitBuffer();

        // 실시간 체력 감소 처리
        life = Mathf.Max(0f, life - hitDamage / 100f);
    }

    public void ResetLife() => life = 1f;

    public void ApplyPreset(ShieldPreset p)
    {
        if (mat == null) return;

        switch (p)
        {
            case ShieldPreset.Default:
                mat.SetColor("_Color", new Color(0.149f, 0.682f, 1.0f));
                mat.SetFloat("_Opacity", 0.76f);
                mat.SetFloat("_ShowHex", 1.0f);
                mat.SetFloat("_HexScale", 3.0f);
                mat.SetFloat("_HexOpacity", 0.13f);
                mat.SetFloat("_EdgeWidth", 0.06f);
                mat.SetFloat("_FresnelPower", 1.8f);
                mat.SetFloat("_FresnelStrength", 1.75f);
                mat.SetFloat("_FlashSpeed", 5.0f);   // 렉 줄이면서 깜빡임 속도 빠르게 튜닝됨
                mat.SetFloat("_FlashIntensity", 0.25f);
                mat.SetFloat("_NoiseScale", 5.3f);
                mat.SetColor("_NoiseEdgeColor", new Color(0.149f, 0.682f, 1.0f));
                mat.SetFloat("_NoiseEdgeWidth", 0.05f);
                mat.SetFloat("_NoiseEdgeIntensity", 5.0f);
                mat.SetFloat("_FlowScale", 2.4f);
                mat.SetFloat("_FlowSpeed", 1.13f);
                mat.SetFloat("_FlowIntensity", 2.0f);
                mat.SetFloat("_HitRingSpeed", 1.75f);
                mat.SetFloat("_HitRingWidth", 0.12f);
                mat.SetFloat("_HitMaxRadius", 0.85f);
                mat.SetFloat("_FadeStart", -1.0f);
                break;

            case ShieldPreset.Droideka:
                mat.SetColor("_Color", new Color(0.349f, 0.573f, 0.969f));
                mat.SetFloat("_Opacity", 0.29f);
                mat.SetFloat("_ShowHex", 0.0f);
                mat.SetFloat("_HexScale", 3.0f);
                mat.SetFloat("_HexOpacity", 0.27f);
                mat.SetFloat("_EdgeWidth", 0.2f);
                mat.SetFloat("_FresnelPower", 1.8f);
                mat.SetFloat("_FresnelStrength", 1.75f);
                mat.SetFloat("_FlashSpeed", 6.0f);
                mat.SetFloat("_FlashIntensity", 0.3f);
                mat.SetFloat("_NoiseScale", 4.0f);
                mat.SetColor("_NoiseEdgeColor", new Color(0.498f, 0.667f, 0.961f));
                mat.SetFloat("_NoiseEdgeWidth", 0.1f);
                mat.SetFloat("_NoiseEdgeIntensity", 0.6f);
                mat.SetFloat("_FlowScale", 6.2f);
                mat.SetFloat("_FlowSpeed", 1.08f);
                mat.SetFloat("_FlowIntensity", 4.0f);
                mat.SetFloat("_HitRingSpeed", 0.8f);
                mat.SetFloat("_HitRingWidth", 0.12f);
                mat.SetFloat("_HitMaxRadius", 2.1f);
                mat.SetFloat("_FadeStart", 1.0f);
                break;
        }
    }

    private void ApplyHitBuffer()
    {
        mat.SetVectorArray(ID_HitPos, hitPositions);
        mat.SetFloatArray(ID_HitTime, hitTimes);
    }

#if UNITY_EDITOR
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 260, 120));
        GUILayout.Label($"[ForceShield] Life: {life:P0}  Reveal: {revealProgress:F2}");
        if (GUILayout.Button(isVisible ? "Deactivate Shield (E)" : "Activate Shield (Q)"))
        {
            if (isVisible) Deactivate(); else Activate();
        }
        if (GUILayout.Button("Simulate Hit (Centre)"))
            RegisterHit(transform.position + transform.up * 1.8f);
        if (GUILayout.Button("Reset Life"))
            ResetLife();
        GUILayout.EndArea();
    }
#endif
}
