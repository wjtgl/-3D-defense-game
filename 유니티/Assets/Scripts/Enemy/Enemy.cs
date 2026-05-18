using System;
using UnityEngine;

// ==========================================
// 인스펙터에서 오브젝트 형식으로 쉐이더 속성을 고르는 구조체
// ==========================================
[Serializable]
public struct ShieldShaderObject
{
    [Tooltip("제어할 쉐이더 프로퍼티의 이름을 정확히 적어주세요. (예: _Metallic, _ShieldAlpha, _DissolveAmount)")]
    public string propertyName;

    private int? _propertyID;
    public int PropertyID
    {
        get
        {
            if (_propertyID == null)
            {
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
    public int maxDefense;     // CSV 원본 방어력 (최대 실드 수치)
    public int currentDefense; // 실시간 타격으로 깎여 나갈 현재 실드 내구도
    public int attackPower;    // 기지 침공 시 가해지는 엑셀 데이터상 공격력

    [Header("특수 상태")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;

    [Header("★ 실드 이펙트 오브젝트 세팅")]
    [Tooltip("랜섬웨어(20001) 몸을 감싸고 있는 '보호막 이펙트 3D 오브젝트'를 하이어라키에서 드래그해서 넣으세요.")]
    public GameObject shieldGameObject;
    [Tooltip("실드가 완전히 부서질 때 터질 스파크 파티클 프리팹 (선택사항)")]
    public GameObject shieldBreakEffect;

    private Renderer[] allRenderers; // 본체 + 실드 이펙트를 모두 포함한 렌더러 배열
    private Renderer shieldRenderer;  // 실드 이펙트 전용 렌더러 캐싱
    private bool isDead = false;
    private bool isShieldBroken = false;

    [Header("실드 쉐이더 속성 매핑 오브젝트")]
    private string shaderColorName = "_Color";
    [SerializeField] private ShieldShaderObject shieldShaderObject;

    void Awake()
    {
        // 1. 자식 오브젝트를 포함한 모든 렌더러를 선제적으로 가져옵니다.
        allRenderers = GetComponentsInChildren<Renderer>();

        // 2. ★ 등록된 실드 이펙트 오브젝트 내부의 렌더러를 초기화 시점에 미리 캐싱합니다.
        if (shieldGameObject != null)
        {
            shieldRenderer = shieldGameObject.GetComponent<Renderer>();
        }
    }

    void Start() => ApplyDataFromTable();

    void ApplyDataFromTable()
    {
        if (DataManager.instance == null) return;
        EnemyData data = DataManager.instance.enemyTable.Find(x => x.ID == enemyID);

        if (data != null)
        {
            enemyName = data.Enemy_Name;
            health = data.HP;
            moveSpeed = data.Move_Speed * 0.1f;
            moneyValue = data.Kill_Reward;
            isAir = data.Is_Air;
            isStealth = data.Is_Stealth;

            // 실드 시스템 초기값 주입 (Ransomware 기준 15)
            maxDefense = data.Defense;
            currentDefense = maxDefense;
            attackPower = data.Attack;

            // ★ 20001번 랜섬웨어 유닛 소환 시 처리 규칙
            if (enemyID == 20001)
            {
                isShieldBroken = false;
                if (shieldGameObject != null)
                {
                    // 쉴드가 남아있으므로 먼저 오브젝트를 활성화
                    shieldGameObject.SetActive(currentDefense > 0);
                }

                // [버그 수정]: shieldGameObject가 활성화된 '직후'에 쉐이더 값을 변경해야 
                // 유니티 엔진이 머티리얼 변화를 씹지 않고 화면에 100% 정상 반영합니다.
                UpdateShieldVisual();
            }
            else
            {
                // 20001번 랜섬웨어가 아니라면 실드 연출용 오브젝트를 완전히 비활성화(숨김)
                if (shieldGameObject != null)
                {
                    shieldGameObject.SetActive(false);
                }
            }

            if (isStealth) { isDetected = false; SetStealthVisual(Color.white, 0.0f); }
            else { isDetected = true; SetStealthVisual(Color.white, 1.0f); }

            gameObject.name = enemyName;
        }
    }

    public void SetStealthVisual(Color targetColor, float alpha)
    {
        if (allRenderers == null) return;
        foreach (Renderer r in allRenderers)
        {
            // 실드 이펙트 오브젝트의 렌더러는 투명화 루프 대상에서 안전하게 제외
            if (r == shieldRenderer) continue;

            foreach (Material mat in r.materials)
            {
                if (mat.name.Contains("Normal") && mat.HasProperty(shaderColorName))
                {
                    Color c = targetColor; c.a = alpha; mat.SetColor(shaderColorName, c);
                }
            }
            r.shadowCastingMode = (alpha <= 0.1f) ?
                UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    public void OnDetected()
    {
        if (!isStealth || isDetected) return;
        isDetected = true;
        SetStealthVisual(Color.red, 0.5f);
    }

    // 타워로부터 포탄 공격을 받을 때 피해 연산
    public void TakeDamage(float amount)
    {
        if (isDead) return;
        if (isStealth && !isDetected) return;

        // 실드가 켜져있을 때는 실드량만큼 데미지 감소
        float finalDamage = Mathf.Max(1f, amount - currentDefense);
        health -= finalDamage;

        // ★ 오직 20001번 (랜섬웨어) 유닛만 충격 시 실드가 박살 나고 비주얼이 변형됨
        if (enemyID == 20001 && currentDefense > 0)
        {
            currentDefense -= 1; // 연타당 실드 내구도 1 삭감
            currentDefense = Mathf.Max(0, currentDefense);

            // 실시간 머티리얼 쉐이더 슬라이더 데이터 업데이트
            UpdateShieldVisual();

            // 실드 내구도가 완벽히 바닥나면 이펙트 3D 오브젝트 자체를 즉시 비활성화 처리
            if (currentDefense <= 0 && !isShieldBroken)
            {
                BreakShieldSystem();
            }
        }

        if (health <= 0) Die();
    }

    // 실드가 바닥난 시점에 물리 이펙트 오브젝트를 꺼버리는 함수
    void BreakShieldSystem()
    {
        isShieldBroken = true;

        // 1. 드래그해서 넣은 실드 이펙트 오브젝트 자체를 하이어라키에서 꺼버립니다.
        if (shieldGameObject != null)
        {
            shieldGameObject.SetActive(false);
            Debug.Log($"<color=cyan><b>[실드 오브젝트 파괴]</b></color> {enemyName}의 보호막 오브젝트가 비활성화되었습니다.");
        }

        // 2. 실드 전용 파괴 폭발 파티클 프리팹 소환 (있을 경우)
        if (shieldBreakEffect != null)
        {
            GameObject fx = Instantiate(shieldBreakEffect, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }
    }

    // ★ 실드 이펙트 머티리얼의 쉐이더 프로퍼티 블록을 밀어내는 핵심 장치
    private void UpdateShieldVisual()
    {
        // 20001번이 아니면 아래 쉐이더 대입 연산을 원천 차단하여 Null 에러 방지
        if (enemyID != 20001 || maxDefense <= 0) return;

        // 인스펙터 문자열 변수 빈값 체크 방어선
        if (string.IsNullOrEmpty(shieldShaderObject.propertyName)) return;

        // 비율 구하기 (꽉 차있으면 1.0f, 다 깎이면 0.0f)
        float shieldRatio = (float)currentDefense / maxDefense;

        // ★ 본체가 아닌 '실드 이펙트 오브젝트'의 머티리얼만 정밀 타겟팅하여 조작
        if (shieldRenderer != null)
        {
            foreach (Material mat in shieldRenderer.materials)
            {
                if (mat.HasProperty(shieldShaderObject.PropertyID))
                {
                    // 실시간 수치 강제 적용 (1.0 -> 맞을수록 점점 감소 -> 0.0)
                    mat.SetFloat(shieldShaderObject.PropertyID, shieldRatio);
                }
            }
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.AddMoney(moneyValue);
            Debug.Log($"<color=yellow>[처치 완료]</color> {enemyName} 제거! +{moneyValue} Gold");
        }
        Destroy(gameObject);
    }
}