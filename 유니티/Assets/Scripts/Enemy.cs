using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("데이터 설정 (CSV ID)")]
    public int enemyID;

    [Header("실시간 상태 (자동 로드)")]
    public string enemyName;
    public float health;
    public float moveSpeed;
    public int moneyValue;
    public int defense; // 탱커형 방어력

    [Header("특수 상태")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;

    private Renderer[] renderers;
    private bool isDead = false;

    // ★ 유니티 설정 확인: Standard Shader = "_Color", URP Lit = "_BaseColor"
    private string shaderColorName = "_Color";

    void Awake()
    {
        // 자식 오브젝트를 포함한 모든 렌더러를 미리 가져옴
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Start()
    {
        ApplyDataFromTable();
    }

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
            defense = data.Defense;

            // 은신 유닛 초기 비주얼 설정
            if (isStealth)
            {
                isDetected = false;
                SetStealthVisual(Color.white, 0.0f); // 완전 투명 시작
            }
            else
            {
                isDetected = true;
                SetStealthVisual(Color.white, 1.0f);
            }

            gameObject.name = enemyName;
        }
    }

    // ★ 머티리얼 이름을 필터링하여 색상/알파 조절
    public void SetStealthVisual(Color targetColor, float alpha)
    {
        if (renderers == null) return;

        foreach (Renderer r in renderers)
        {
            foreach (Material mat in r.materials)
            {
                // 머티리얼 이름에 "Normal"이 포함된 것만 변경
                if (mat.name.Contains("Normal"))
                {
                    if (mat.HasProperty(shaderColorName))
                    {
                        Color c = targetColor;
                        c.a = alpha;
                        mat.SetColor(shaderColorName, c);
                    }
                }
            }
            // 은신(투명) 중일 때는 그림자도 꺼서 완벽히 숨김
            r.shadowCastingMode = (alpha <= 0.1f) ?
                UnityEngine.Rendering.ShadowCastingMode.Off :
                UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    // 타워가 감지했을 때 호출
    public void OnDetected()
    {
        if (!isStealth || isDetected) return;
        isDetected = true;
        SetStealthVisual(Color.red, 0.5f); // 붉은색 50% 노출
    }

    // 데미지 계산 (방어력 적용 및 은신 무적 처리)
    public void TakeDamage(float amount)
    {
        if (isDead) return;

        // ★ 관통 총알이 지나가도 은신 중(미탐지)이면 데미지 무시
        if (isStealth && !isDetected) return;

        // 최종 데미지 = 공격력 - 방어력 (최소 1 보장)
        float finalDamage = Mathf.Max(1f, amount - defense);
        health -= finalDamage;

        if (health <= 0) Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        Destroy(gameObject);
    }
}
