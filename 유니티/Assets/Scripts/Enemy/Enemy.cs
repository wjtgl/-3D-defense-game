using System;
using UnityEngine;

// ==========================================
// 인스펙터에서 오브젝트 형식으로 셰이더 속성을 고르는 구조체
// ==========================================
[Serializable]
public struct ShieldShaderObject
{
    [Tooltip("코드 내부에서 자동으로 _Life 프로퍼티를 조준하므로, 인스펙터에서 이 칸은 완전히 비워두셔도 됩니다.")]
    public string propertyName;

    private int? _propertyID;
    public int PropertyID
    {
        get
        {
            if (_propertyID == null)
            {
                if (string.IsNullOrEmpty(propertyName))
                    propertyName = "_Life";
                _propertyID = Shader.PropertyToID(propertyName);
            }
            return _propertyID.Value;
        }
    }
}

public class Enemy : MonoBehaviour
{
    [Header("데이터 설정 (CSV ID)")]
    public int enemyID;

    [Header("실시간 상태 (자동 로드)")]
    public string enemyName;
    public float health;
    public float moveSpeed;
    public int moneyValue;

    [Header("탱커형 방어력 및 실드 설정")]
    public int maxDefense;      // CSV 원본 방어력 (최대 실드 수치)
    public int currentDefense;  // 실시간 타격으로 깎여 나갈 현재 실드 내구도
    public int attackPower;     // 기지 침공 시 가해지는 공격력

    [Header("특수 상태")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;

    [Header("★ 실드 이펙트 오브젝트 세팅")]
    [Tooltip("빈 오브젝트가 아니라, SciFiShield 머티리얼이 씌워져 있는 진짜 '실드 구체(Sphere)' 자식 오브젝트를 넣으세요.")]
    public GameObject shieldGameObject;
    [Tooltip("실드가 완전히 부서질 때 터질 파편 스파크 파티클 프리팹 (선택사항)")]
    public GameObject shieldBreakEffect;

    [Header("실드 쉐이더 속성 매핑 오브젝트")]
    [SerializeField] private ShieldShaderObject shieldShaderObject;

    // ── 내부 캐싱 및 SFX 셰이더 컨트롤 변수 ───────────────────────────
    private Renderer[] allRenderers;   // 본체 + 실드 포함 전체 렌더러 배열
    private Renderer shieldRenderer;   // 실드 이펙트 전용 렌더러 캐싱
    private ParticleSystem shieldParticle; // 실드 내부에 있을 파티클 시스템 캐싱
    private Material shieldRuntimeMaterial; // 런타임 독립 인스턴스 머티리얼 복사본
    private const string shaderColorName = "_Color";

    private bool isDead = false;
    private bool isShieldBroken = false;

    // SciFiShield 셰이더 규격 전용 6축 충격파 링버퍼 변수들
    private const int MAX_HITS = 6;
    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS];
    private int hitIndex = 0;

    private static readonly int ID_HitPos = Shader.PropertyToID("_HitPos");
    private static readonly int ID_HitTime = Shader.PropertyToID("_HitTime");

    // ── 탱커 판별 프로퍼티 (20001 전용) ────────────────────────
    private bool IsRansomware => enemyID == 20001;

    // ===========================================================
    void Awake()
    {
        // 프리팹 내부에 세트로 묶인 자식 실드 컴포넌트들을 정밀 탐색 및 추출
        if (shieldGameObject != null)
        {
            shieldRenderer = shieldGameObject.GetComponent<Renderer>();
            if (shieldRenderer == null)
            {
                shieldRenderer = shieldGameObject.GetComponentInChildren<Renderer>(true);
            }
            shieldParticle = shieldGameObject.GetComponentInChildren<ParticleSystem>(true);
        }

        // 전체 렌더러 자동 수집 (은신 기능용)
        allRenderers = GetComponentsInChildren<Renderer>(true);

        // 링버퍼 충격파 데이터를 과거 시간(-999f)으로 밀어내어 초기 생성 시 충격 무늬 숨김
        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0, 1.8f, 0, 0);
            hitTimes[i] = -999f;
        }
    }

    void Start() => ApplyDataFromTable();

    // ===========================================================
    void ApplyDataFromTable()
    {
        if (DataManager.instance == null) return;

        EnemyData data = DataManager.instance.enemyTable.Find(x => x.ID == enemyID);
        if (data == null) return;

        // ── 기본 스탯 자동 적용 ──────────────────────────────────────
        enemyName = data.Enemy_Name;
        health = data.HP;
        moveSpeed = data.Move_Speed * 0.1f;
        moneyValue = data.Kill_Reward;
        isAir = data.Is_Air;
        isStealth = data.Is_Stealth;
        attackPower = data.Attack;

        maxDefense = data.Defense;
        currentDefense = maxDefense;

        // ── 실드 실시간 동기화 가동 ──
        if (IsRansomware && shieldGameObject != null)
        {
            isShieldBroken = false;

            // 1. 실드가 남아있으므로 화면에 강제로 활성화(true) 처리
            shieldGameObject.SetActive(currentDefense > 0);

            // [에러 해결 핵심 핵심]: 스폰 직후 타이밍에는 에러를 유발하는 .material 접근을 절대 하지 않고,
            // 안전하게 공유 재질(sharedMaterial) 상태에서만 초기 비주얼 수치를 갱신합니다.
            if (shieldRenderer != null && shieldRenderer.sharedMaterial != null)
            {
                if (shieldRenderer.sharedMaterial.HasProperty(shieldShaderObject.PropertyID))
                {
                    shieldRenderer.sharedMaterial.SetFloat(shieldShaderObject.PropertyID, 1.0f); // 가득 찬 상태(1.0) 주입
                }
            }

            // 2. 만약 실드에 파티클 시스템도 겸비되어 있다면 가동
            if (shieldParticle != null && currentDefense > 0)
            {
                shieldParticle.Clear();
                shieldParticle.Play();
            }
        }
        else
        {
            // 20001번 랜섬웨어가 아니라면 실드 껍데기를 하이어라키에서 완전히 비활성화(숨김)
            if (shieldGameObject != null) shieldGameObject.SetActive(false);
        }

        // ── 은신 초기 비주얼 ────────────────────────────────────
        if (isStealth) { isDetected = false; SetStealthVisual(Color.white, 0f); }
        else { isDetected = true; SetStealthVisual(Color.white, 1f); }

        gameObject.name = enemyName;
    }

    // ===========================================================
    //  스텔스 비주얼 (실드 렌더러는 본체 투명화 루프 대상에서 안전 제외)
    // ===========================================================
    public void SetStealthVisual(Color targetColor, float alpha)
    {
        if (allRenderers == null) return;

        foreach (Renderer r in allRenderers)
        {
            if (shieldRenderer != null && r == shieldRenderer) continue;

            foreach (Material mat in r.sharedMaterials)
            {
                if (mat != null && mat.name.Contains("Normal") && mat.HasProperty(shaderColorName))
                {
                    Color c = targetColor;
                    c.a = alpha;
                    mat.SetColor(shaderColorName, c);
                }
            }
            r.shadowCastingMode = alpha <= 0.1f
                ? UnityEngine.Rendering.ShadowCastingMode.Off
                : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    public void OnDetected()
    {
        if (!isStealth || isDetected) return;
        isDetected = true;
        SetStealthVisual(Color.red, 0.5f);
    }

    // ===========================================================
    //  피해 연산 및 실시간 타격 월드 위치 연동 (링버퍼 투사)
    // ===========================================================
    public void TakeDamage(float amount)
    {
        // 타격 부위 좌표를 인지하지 못하는 포탄의 경우 최적 연산을 위해 몬스터 중심부를 타격점으로 우회 변환
        TakeDamage(amount, transform.position + transform.up * 1.0f);
    }

    public void TakeDamage(float amount, Vector3 hitWorldPosition)
    {
        if (isDead) return;
        if (isStealth && !isDetected) return;

        // 실드가 작동 중일 때는 실드 방어력 수치만큼 가해지는 데미지 경감 (최소 1 피해 보장)
        float finalDamage = Mathf.Max(1f, amount - currentDefense);
        health -= finalDamage;

        // ── 20001 Ransomware 전용 실드 타격 및 셰이더 파동 전송 ────────────────
        if (IsRansomware && currentDefense > 0)
        {
            currentDefense = Mathf.Max(0, currentDefense - 1);

            // ★ [에러 우회 장치]: 최초 타격을 받아 데미지 연산이 실제로 굴러가는 '인게임 런타임 상황'에서
            // 안전하게 .material에 접근하여 독립된 실시간 복사본 재질을 딱 한 번 생성해 냅니다.
            if (shieldRenderer != null && shieldRuntimeMaterial == null)
            {
                shieldRuntimeMaterial = shieldRenderer.material; // 완벽한 인스턴스 복사본 탄생!
            }

            // 타격 부위의 월드 좌표를 SFX 쉴드가 연산할 수 있는 로컬 오브젝트 공간 좌표계로 실시간 역변환
            if (shieldGameObject != null)
            {
                Vector3 localPos = shieldGameObject.transform.InverseTransformPoint(hitWorldPosition);
                int idx = hitIndex % MAX_HITS;
                hitIndex++;

                hitPositions[idx] = new Vector4(localPos.x, localPos.y, localPos.z, 0f);
                hitTimes[idx] = Time.timeSinceLevelLoad;

                ApplyHitBuffer(); // 육각 링버퍼 이펙트 전송
            }

            UpdateShieldVisual(); // _Life 수치 슬라이더 실시간 감소 적용

            // 실드가 완벽하게 박살 나는 임계점(0) 도달 시 실드 제거 루틴 실행
            if (currentDefense <= 0 && !isShieldBroken)
                BreakShieldSystem();
        }

        if (health <= 0) Die();
    }

    // ===========================================================
    //  실드 파괴 및 파티클 안전 정지 처리
    // ===========================================================
    private void BreakShieldSystem()
    {
        isShieldBroken = true;

        if (shieldGameObject != null)
        {
            if (shieldParticle != null)
            {
                shieldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            // 쉴드 오브젝트 화면에서 끄기
            shieldGameObject.SetActive(false);
            Debug.Log($"<color=cyan><b>[실드 해제 완료]</b></color> {enemyName}의 헥사곤 실드 배리어가 파괴되었습니다.");
        }

        // 실드가 터질 때 사방으로 퍼질 파괴 스파크 파티클 프리팹 소환 (있을 경우만)
        if (shieldBreakEffect != null)
        {
            GameObject fx = Instantiate(shieldBreakEffect, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }
    }

    // ===========================================================
    //  실드 이펙트 머티리얼 쉐이더 값 실시간 동기화 (_Life 연동)
    // ===========================================================
    private void UpdateShieldVisual()
    {
        if (!IsRansomware || maxDefense <= 0 || shieldRuntimeMaterial == null) return;

        float shieldRatio = (float)currentDefense / maxDefense;

        // 안전하게 인스턴스화된 독점 복사 재질에만 실시간 수치 차감 주입
        if (shieldRuntimeMaterial.HasProperty(shieldShaderObject.PropertyID))
        {
            shieldRuntimeMaterial.SetFloat(shieldShaderObject.PropertyID, shieldRatio);
        }
    }

    // ===========================================================
    //  셰이더 링버퍼 전송 장치 (실시간 인스턴스 재질 밀어넣기)
    // ===========================================================
    private void ApplyHitBuffer()
    {
        if (!IsRansomware || shieldRuntimeMaterial == null) return;

        // 충격파 6축 좌표 및 타임 버퍼 데이터를 복사본 셰이더로 안전하게 주입
        shieldRuntimeMaterial.SetVectorArray(ID_HitPos, hitPositions);
        shieldRuntimeMaterial.SetFloatArray(ID_HitTime, hitTimes);
    }

    // ===========================================================
    //  처치 골드 보상 지급 및 오브젝트 디스폰
    // ===========================================================
    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.AddMoney(moneyValue);
            Debug.Log($"<color=yellow>[처치 완료]</color> {enemyName} 처치 성공! +{moneyValue} Gold");
        }

        Destroy(gameObject);
    }
}