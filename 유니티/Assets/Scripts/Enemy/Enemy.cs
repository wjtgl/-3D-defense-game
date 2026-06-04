using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 인스펙터에서 오브젝트 형식으로 셰이더 속성을 고르는 구조체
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
    public float maxHealth;     // 보스 및 대형 체력바 UI 연동용 최대체력 박제
    public float moveSpeed;     // 디버프나 진화 버프가 적용되기 전의 순수 기본 속도
    private float currentSpeed; // 디버프 및 진화 속도가 반영된 최종 물리 이동 속도
    public int moneyValue;

    [Header("탱커型 방어력 및 실드 설정")]
    public int maxDefense;      // CSV 원본 방어력 (최대 실드 수치)
    public int currentDefense;  // 실시간 타격으로 깎여 나갈 현재 실드 내구도
    public int attackPower;     // 기지 침공 시 가해지는 공격력

    [Header("특수 상태")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;
    public bool debuffImmune;
    public bool isInvincible = false; // ★ [진화 2번 기믹] 무적 타임 작동 상태 플래그

    [Header("★ 실드 이펙트 오브젝트 세팅")]
    [Tooltip("빈 오브젝트가 아니라, SciFiShield 머티리얼이 씌워져 있는 진짜 '실드 구체(Sphere)' 자식 오브젝트를 넣으세요.")]
    public GameObject shieldGameObject;
    [Tooltip("실드가 완전히 부서질 때 터질 파편 스파크 파티클 프리팹 (선택사항)")]
    public GameObject shieldBreakEffect;

    [Header("실드 쉐이더 속성 매핑 오브젝트")]
    [SerializeField] private ShieldShaderObject shieldShaderObject;

    // ── 실시간 디버프 연산 상태 변수들 ──
    private bool isStunned = false;       // 기절 정지 상태 여부
    private float activeSlowPercent = 0f;  // 현재 적용 중인 감속 백분율
    private Coroutine slowCoroutine;
    private Coroutine stunCoroutine;

    // ── 적 진화 데이터 제어 변수들 센터 ──
    private bool isEvolvable = false;   // CSV의 Is_Evolvable 연동
    private int enmEvoID = -1;          // CSV의 ENM_EVO (대문자 자동 연동 락인)
    private bool hasEvolved = false;    // 진화 기믹이 단 한 번만 실행되도록 잡는 안전 장치

    // 내부 캐싱 및 SFX 셰이더 컨트롤 변수
    private Renderer[] allRenderers;   // 본체 + 실드 전체 렌더러 (스텔스 변환 제어용)
    private Renderer shieldRenderer;
    private ParticleSystem shieldParticle;
    private Material shieldRuntimeMaterial;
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

    // 보스 식별 프로퍼티 판정 구역 (20051: 중간보스, 20052: 최종보스 시트 맞춤형 개조)
    public bool IsMidBoss => enemyID == 20051;
    public bool IsFinalBoss => enemyID == 20052;
    public bool IsBoss => IsMidBoss || IsFinalBoss;

    void Awake()
    {
        if (shieldGameObject != null)
        {
            shieldRenderer = shieldGameObject.GetComponent<Renderer>();
            if (shieldRenderer == null)
                shieldRenderer = shieldGameObject.GetComponentInChildren<Renderer>(true);
            shieldParticle = shieldGameObject.GetComponentInChildren<ParticleSystem>(true);
        }

        allRenderers = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0, 1.8f, 0, 0);
            hitTimes[i] = -999f;
        }
    }

    void Start() => ApplyDataFromTable();

    /// <summary>
    /// DataManager에서 파싱한 엑셀 데이터를 바탕으로 몬스터의 스탯과 보스 여부, 진화 타이머를 세팅합니다.
    /// </summary>
    void ApplyDataFromTable()
    {
        if (DataManager.instance == null) return;

        EnemyData data = DataManager.instance.enemyTable.Find(x => x.ID == enemyID);
        if (data == null)
        {
            Debug.LogError($"[Enemy] 에러: 적 테이블에 ID [{enemyID}]번 데이터가 없습니다! 시트를 확인하세요.");
            return;
        }

        // 1. 마스터 데이터 테이블 동기화 주입
        enemyName = data.Enemy_Name;
        health = data.HP;
        maxHealth = data.HP;
        moveSpeed = data.Move_Speed * 0.1f; // 디펜스 트랙 그리드 배속 단위 보정
        currentSpeed = moveSpeed;
        moneyValue = data.Kill_Reward;
        isAir = data.Is_Air;
        isStealth = data.Is_Stealth;
        debuffImmune = data.Debuff_Immune;

        maxDefense = data.Shield; // 시트의 Shield 데이터를 실드 내구도로 장착
        currentDefense = maxDefense;

        // 2. ★ [버그 완전 해결]: DataManager의 변수 대소문자(ENM_EVO)와 100% 싱크로 매칭
        isEvolvable = data.Is_Evolvable;
        enmEvoID = data.ENM_EVO;

        // 3. 진화 가능 대상 유닛일 경우 타이머 가동 (진화.csv 스케줄러 작동)
        if (isEvolvable && enmEvoID >= 2001)
        {
            StartCoroutine(CheckEvolutionTrigger());
        }

        // 4. 보스 진입 로그 시각화 출력
        if (IsMidBoss) Debug.LogWarning($"<color=orange><b>[MID-BOSS APPEAR]</b></color> 중간보스 [{enemyName}] (ID: {enemyID}) 전장 진입!");
        else if (IsFinalBoss) Debug.LogWarning($"<color=red><b>[FINAL-BOSS APPEAR]</b></color> ⚠️최종보스⚠️ [{enemyName}] (ID: {enemyID}) 전장 진입!");

        // 5. 실드 오브젝트 이니셜라이징
        if (maxDefense > 0 && shieldGameObject != null)
        {
            isShieldBroken = false;
            shieldGameObject.SetActive(true);
            if (shieldParticle != null) shieldParticle.Play();
        }
        else
        {
            if (shieldGameObject != null) shieldGameObject.SetActive(false);
        }

        // 스텔스 모드에 따른 초기 알파 상태 정의
        if (isStealth) { isDetected = false; SetStealthVisual(Color.white, 0f); }
        else { isDetected = true; SetStealthVisual(Color.white, 1f); }

        gameObject.name = enemyName;
    }

    /// <summary>
    /// ★ [진화 시스템 핵심 코루틴]: 시트에 짜놓은 기믹 번호(1~3)에 맞춰 독립적인 진화 스킬을 구현합니다.
    /// </summary>
    IEnumerator CheckEvolutionTrigger()
    {
        if (DataManager.instance == null || DataManager.instance.evolveTable == null) yield break;

        EvolveData evoData = DataManager.instance.evolveTable.Find(x => x.ID == enmEvoID);
        if (evoData == null) yield break;

        // 1. 엑셀 진화 시트에 설정된 각 몹 고유의 진화 시간(15초, 20초, 25초)만큼 런타임 대기합니다.
        yield return new WaitForSeconds(evoData.Trigger_Time);

        if (isDead || hasEvolved) yield break;
        hasEvolved = true; // 중복 진화 방지 락 걸기

        Debug.Log($"<color=magenta><b>[적 진화 기믹 발동]</b></color> {enemyName}이(가) 특수 능력 [{evoData.Evolve_Name}]을(를) 시전합니다!");

        switch (evoData.Gimmick_Type)
        {
            case 1: // ── [기믹 1]: 분열 및 대시 (Worm_1 계열) ──
                // 파라미터 1의 배수만큼 속도 고속 증가 버프
                moveSpeed *= evoData.Param_1;
                currentSpeed = moveSpeed;

                // Waypoints 스크립트의 에너미 프리팹 목록에서 분열 타겟 ID(20014번 등) 프리팹을 정밀 서칭합니다.
                if (evoData.Spawn_Enemy_ID > 0 && evoData.Spawn_Count > 0)
                {
                    Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
                    GameObject targetSpawnPrefab = null;

                    if (waveSystem != null && waveSystem.enemyPrefabs != null)
                    {
                        foreach (GameObject prefab in waveSystem.enemyPrefabs)
                        {
                            Enemy eScript = prefab.GetComponent<Enemy>();
                            if (eScript != null && eScript.enemyID == evoData.Spawn_Enemy_ID)
                            {
                                targetSpawnPrefab = prefab;
                                break;
                            }
                        }
                    }

                    // 분열 프리팹을 성공적으로 찾았다면 지정된 수량(Spawn_Count)만큼 안전하게 복제 생성합니다.
                    if (targetSpawnPrefab != null)
                    {
                        for (int i = 0; i < evoData.Spawn_Count; i++)
                        {
                            Vector3 spawnOffset = transform.position + transform.right * ((i + 1) * 0.6f);
                            GameObject child = Instantiate(targetSpawnPrefab, spawnOffset, transform.rotation);

                            Enemy childEnemy = child.GetComponent<Enemy>();
                            if (childEnemy != null)
                            {
                                childEnemy.enemyID = evoData.Spawn_Enemy_ID;
                                childEnemy.hasEvolved = true; // 태어난 자식은 더 이상 진화하지 못하도록 제어
                            }

                            // 몬스터 이동 스크립트(MonsterMovement)의 진행 방향 트랙 경로 동기화
                            MonsterMovement parentMove = GetComponent<MonsterMovement>();
                            MonsterMovement childMove = child.GetComponent<MonsterMovement>();
                            if (parentMove != null && childMove != null)
                            {
                                childMove.pathIndex = parentMove.pathIndex; // 0번 길 또는 1번 길 인덱스 계승
                            }
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[진화 경고] Waypoints 에너미 리스트에 ID {evoData.Spawn_Enemy_ID}번 분열 유닛이 등록되어 있지 않습니다!");
                    }
                }
                break;

            case 2: // ── [기믹 2]: 무적 배리어 (Ransomware 계열) ──
                // Param_1에 입력된 초 동안 무적 상태 코루틴 가동
                StartCoroutine(EvolveInvincibleRoutine(evoData.Param_1));
                break;

            case 3: // ── [기믹 3]: 강제 은신 스텔스 모드 전이 (Trojan 계열) ──
                isStealth = true;
                isDetected = false;
                SetStealthVisual(Color.gray, 0.2f); // 타워 시야에서 강제 해제시키는 불투명 회색 스텔스 시각화 가동
                break;
        }
    }

    /// <summary>
    /// 기믹 2번용 무적 처리 루틴
    /// </summary>
    IEnumerator EvolveInvincibleRoutine(float duration)
    {
        isInvincible = true;
        if (shieldGameObject != null) shieldGameObject.SetActive(true); // 무적 중 배리어 이펙트 강조

        yield return new WaitForSeconds(duration);

        isInvincible = false;
        // 원래 실드 내구도(currentDefense)가 아예 없었다면 비활성화 처리
        if (currentDefense <= 0 && shieldGameObject != null) shieldGameObject.SetActive(false);
    }

    /// <summary>
    /// 이동 무브 컴포넌트에서 실시간으로 가져갈 속도 호출 함수 (기절 시 0 반환)
    /// </summary>
    public float GetCurrentSpeed()
    {
        if (isStunned) return 0f;
        return currentSpeed;
    }

    /// <summary>
    /// 포탑 총알로부터 60000번대 디버프 기술 ID를 받아와 슬로우/스턴을 거는 연산 장치
    /// </summary>
    public void ApplySkillDebuff(int skillID)
    {
        // 보스처럼 디버프 면역(Debuff_Immune=1)이 지정되어 있거나 무적 상태면 패스합니다.
        if (debuffImmune || isInvincible) return;

        if (DataManager.instance == null) return;
        SkillData skill = DataManager.instance.skillTable.Find(x => x.ID == skillID);
        if (skill == null) return;

        // 1. 알약 타워 계열: 슬로우 (Skill_Type == 1)
        if (skill.Skill_Type == 1)
        {
            if (slowCoroutine != null) StopCoroutine(slowCoroutine);
            slowCoroutine = StartCoroutine(SlowRoutine(skill.Slow_percent, skill.Debuff_Duration));
        }
        // 2. 전기 타워 계열: 기절 정지 (Skill_Type == 2)
        else if (skill.Skill_Type == 2)
        {
            if (stunCoroutine != null) StopCoroutine(stunCoroutine);
            stunCoroutine = StartCoroutine(StunRoutine(skill.Debuff_Duration));
        }
    }

    IEnumerator SlowRoutine(float slowPercent, float duration)
    {
        activeSlowPercent = slowPercent;
        currentSpeed = moveSpeed * ((100f - activeSlowPercent) / 100f);

        yield return new WaitForSeconds(duration);

        currentSpeed = moveSpeed;
        activeSlowPercent = 0f;
    }

    IEnumerator StunRoutine(float duration)
    {
        isStunned = true;
        yield return new WaitForSeconds(duration);
        isStunned = false;
    }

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

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, transform.position + transform.up * 1.0f);
    }

    public void TakeDamage(float amount, Vector3 hitWorldPosition)
    {
        if (isDead) return;

        // ★ [진화 2번 무적 감지]: 무적 타임 버프 상태일 때는 데미지를 1도 입지 않고 연산을 가차없이 튕겨냅니다.
        if (isInvincible) return;

        if (isStealth && !isDetected) return;

        float finalDamage = amount;

        // 실드 내구도가 남아있을 때의 피해 경감 시스템 가동
        if (currentDefense > 0)
        {
            finalDamage = Mathf.Max(1f, amount - 1f);
            currentDefense = Mathf.Max(0, currentDefense - 1);

            if (shieldRenderer != null && shieldRuntimeMaterial == null)
                shieldRuntimeMaterial = shieldRenderer.material;

            if (shieldGameObject != null)
            {
                Vector3 localPos = shieldGameObject.transform.InverseTransformPoint(hitWorldPosition);
                int idx = hitIndex % MAX_HITS;
                hitIndex++;

                hitPositions[idx] = new Vector4(localPos.x, localPos.y, localPos.z, 0f);
                hitTimes[idx] = Time.timeSinceLevelLoad;

                ApplyHitBuffer();
            }

            UpdateShieldVisual();

            if (currentDefense <= 0 && !isShieldBroken)
                BreakShieldSystem();
        }

        health -= finalDamage;
        if (health <= 0) Die();
    }

    private void BreakShieldSystem()
    {
        isShieldBroken = true;
        if (shieldGameObject != null)
        {
            if (shieldParticle != null)
                shieldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            shieldGameObject.SetActive(false);
        }

        if (shieldBreakEffect != null)
        {
            GameObject fx = Instantiate(shieldBreakEffect, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }
    }

    private void UpdateShieldVisual()
    {
        if (maxDefense <= 0 || shieldRuntimeMaterial == null) return;
        float shieldRatio = (float)currentDefense / maxDefense;
        if (shieldRuntimeMaterial.HasProperty(shieldShaderObject.PropertyID))
            shieldRuntimeMaterial.SetFloat(shieldShaderObject.PropertyID, shieldRatio);
    }

    private void ApplyHitBuffer()
    {
        if (shieldRuntimeMaterial == null) return;
        shieldRuntimeMaterial.SetVectorArray(ID_HitPos, hitPositions);
        shieldRuntimeMaterial.SetFloatArray(ID_HitTime, hitTimes);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (MoneyManager.instance != null)
            MoneyManager.instance.AddMoney(moneyValue);

        Destroy(gameObject);
    }
}