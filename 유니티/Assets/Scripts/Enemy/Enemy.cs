using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── ★ 실드 라이프 비주얼 연동 구조체 정의 ──
[Serializable]
public struct ShieldShaderObject
{
    public string propertyName;
    private int? _propertyID;
    public int PropertyID
    {
        get
        {
            if (_propertyID == null)
            {
                if (string.IsNullOrEmpty(propertyName)) propertyName = "_Life";
                _propertyID = Shader.PropertyToID(propertyName);
            }
            return _propertyID.Value;
        }
    }
}

// ── ★ 적 인게임 스탯 및 3대 진화 쿨타임 제어 핵심 클래스 ──
public class Enemy : MonoBehaviour
{
    [Header("데이터 설정 (CSV ID)")]
    public int enemyID;

    [Header("실시간 상태 (자동 로드)")]
    public string enemyName;
    public float health;
    public float maxHealth;
    public float moveSpeed;
    private float currentSpeed;
    public int moneyValue;
    public int baseDamage;

    [Header("탱커형 방어력 및 실드 설정")]
    public int maxDefense;
    public int currentDefense;
    public int attackPower;

    [Header("특수 상태")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;
    public bool debuffImmune;
    public bool isInvincible = false;

    [Header("실드 이펙트 오브젝트 세팅")]
    public GameObject shieldGameObject;
    public GameObject shieldBreakEffect;

    [Header("실드 쉐이더 속성 매핑 오브젝트")]
    [SerializeField] private ShieldShaderObject shieldShaderObject;

    private bool isStunned = false;
    private float activeSlowPercent = 0f;
    private Coroutine slowCoroutine;
    private Coroutine stunCoroutine;

    private bool isEvolvable = false;
    private int enmEvoID = -1;
    private bool hasEvolved = false;

    private Renderer[] allRenderers;
    private Renderer shieldRenderer;
    private ParticleSystem shieldParticle;
    private Material shieldRuntimeMaterial;
    private const string shaderColorName = "_Color";

    private bool isDead = false;
    private bool isShieldBroken = false;

    private const int MAX_HITS = 6;
    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS];
    private int hitIndex = 0;

    private static readonly int ID_HitPos = Shader.PropertyToID("_HitPos");
    private static readonly int ID_HitTime = Shader.PropertyToID("_HitTime");

    void Awake()
    {
        if (shieldGameObject != null)
        {
            shieldRenderer = shieldGameObject.GetComponent<Renderer>() ?? shieldGameObject.GetComponentInChildren<Renderer>(true);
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

    void ApplyDataFromTable()
    {
        if (DataManager.instance == null) return;

        EnemyData data = DataManager.instance.enemyTable.Find(x => x.ID == enemyID);
        if (data == null) { Debug.LogError($"[Enemy] 에러: 적 테이블에 ID [{enemyID}]번 데이터가 없습니다!"); return; }

        enemyName = data.Enemy_Name;
        health = data.HP; maxHealth = data.HP;
        moveSpeed = data.Move_Speed * 0.1f; currentSpeed = moveSpeed;
        moneyValue = data.Kill_Reward;
        isAir = data.Is_Air; isStealth = data.Is_Stealth;
        debuffImmune = data.Debuff_Immune;
        maxDefense = data.Shield; currentDefense = maxDefense;
        baseDamage = data.ENM_DMG;
        isEvolvable = data.Is_Evolvable; enmEvoID = data.ENM_EVO;

        if (isEvolvable && enmEvoID >= 2001) StartCoroutine(CheckEvolutionTrigger());

        if (maxDefense > 0 && shieldGameObject != null)
        {
            isShieldBroken = false; shieldGameObject.SetActive(true);
            if (shieldParticle != null) shieldParticle.Play();
        }
        else if (shieldGameObject != null) shieldGameObject.SetActive(false);

        isDetected = !isStealth;
        SetStealthVisual(Color.white, isStealth ? 0f : 1f);
        gameObject.name = enemyName;
    }

    /// <summary>
    /// ★ [기획 보정 완료]: 웜 진화 시 이동 속도가 빨라지는 시스템을 완전히 제거했습니다.
    /// 이제 쿨타임마다 오직 '전방 대쉬 돌격 연출'만 깔끔하게 실행하고 자식 웜을 사출합니다.
    /// </summary>
    IEnumerator CheckEvolutionTrigger()
    {
        if (DataManager.instance == null || DataManager.instance.evolveTable == null) yield break;

        EvolveData evoData = DataManager.instance.evolveTable.Find(x => x.ID == enmEvoID);
        if (evoData == null) yield break;

        // 최초 생존 트리거 시간 대기
        yield return new WaitForSeconds(evoData.Trigger_Time);

        MonsterMovement movement = GetComponent<MonsterMovement>();

        while (!isDead)
        {
            // 현재 게임 웨이브 고유 ID가 기준선 이상일 때만 가동
            if (GameManager.instance != null && GameManager.instance.currentWaveID >= evoData.Trigger_Wave)
            {
                hasEvolved = true;
                Debug.Log($"<color=magenta><b>[진화 격발]</b></color> {enemyName} 능력 사용 ➡️ 현재 웨이브 ID: {GameManager.instance.currentWaveID}");

                switch (evoData.Gimmick_Type)
                {
                    // ─── 기믹 1: 순수 전방 대쉬 돌격 + 새끼 웜 분열 사출 ───
                    case 1:
                        // ★ [수정]: 기존의 moveSpeed *= evoData.Param_1; 코드를 완전히 지웠습니다!
                        // 이제 기본 이동 속도는 일정하게 유지됩니다.

                        // MonsterMovement를 타격해 정면 방향으로 4.5배속의 임시 대쉬 기동(0.4초간)만 실행합니다.
                        if (movement != null)
                        {
                            movement.TriggerDash(4.5f, 0.4f);
                        }

                        // 하위 분열체 프리팹 실시간 사출 복사
                        if (evoData.Spawn_Enemy_ID > 0 && evoData.Spawn_Count > 0)
                        {
                            Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
                            GameObject targetSpawnPrefab = null;

                            if (waveSystem != null && waveSystem.enemyPrefabs != null)
                            {
                                foreach (GameObject prefab in waveSystem.enemyPrefabs)
                                {
                                    if (prefab.GetComponent<Enemy>().enemyID == evoData.Spawn_Enemy_ID)
                                    {
                                        targetSpawnPrefab = prefab; break;
                                    }
                                }
                            }

                            if (targetSpawnPrefab != null)
                            {
                                for (int i = 0; i < evoData.Spawn_Count; i++)
                                {
                                    Vector3 spawnOffset = transform.position - transform.forward * 0.5f + transform.right * ((i + 1) * 0.4f);
                                    GameObject child = Instantiate(targetSpawnPrefab, spawnOffset, transform.rotation);

                                    child.GetComponent<Enemy>().enemyID = evoData.Spawn_Enemy_ID;
                                    child.GetComponent<Enemy>().hasEvolved = true;

                                    if (movement != null && child.GetComponent<MonsterMovement>() != null)
                                    {
                                        child.GetComponent<MonsterMovement>().pathIndex = movement.pathIndex;
                                    }
                                }
                            }
                        }
                        break;

                    // ─── 기믹 2: Immutable 무적 베리어 ───
                    case 2:
                        StartCoroutine(EvolveInvincibleRoutine(evoData.Param_1));
                        break;

                    // ─── 기믹 3: Undetected 절대 은신 ───
                    case 3:
                        StartCoroutine(EvolveStealthRoutine(evoData.Param_1));
                        break;
                }
            }

            float currentCooldown = evoData.Cooldown > 0 ? evoData.Cooldown : 5f;
            yield return new WaitForSeconds(currentCooldown);
        }
    }

    IEnumerator EvolveInvincibleRoutine(float duration)
    {
        isInvincible = true;
        if (shieldGameObject != null) { shieldGameObject.SetActive(true); if (shieldParticle != null) shieldParticle.Play(); }
        yield return new WaitForSeconds(duration);
        isInvincible = false;
        if (currentDefense <= 0 && shieldGameObject != null) shieldGameObject.SetActive(false);
    }

    IEnumerator EvolveStealthRoutine(float duration)
    {
        isStealth = true; isDetected = false; SetStealthVisual(Color.gray, 0.25f);
        yield return new WaitForSeconds(duration);
        isStealth = false; isDetected = true; SetStealthVisual(Color.white, 1.0f);
    }

    public float GetCurrentSpeed() => isStunned ? 0f : currentSpeed;

    public void ApplySkillDebuff(int skillID)
    {
        if (debuffImmune || isInvincible || DataManager.instance == null) return;
        SkillData skill = DataManager.instance.skillTable.Find(x => x.ID == skillID);
        if (skill == null) return;

        if (skill.Skill_Type == 1)
        {
            if (slowCoroutine != null) StopCoroutine(slowCoroutine);
            slowCoroutine = StartCoroutine(SlowRoutine(skill.Slow_percent, skill.Debuff_Duration));
        }
        else if (skill.Skill_Type == 2)
        {
            if (stunCoroutine != null) StopCoroutine(stunCoroutine);
            stunCoroutine = StartCoroutine(StunRoutine(skill.Debuff_Duration));
        }
    }

    IEnumerator SlowRoutine(float slowPercent, float duration)
    {
        activeSlowPercent = slowPercent; currentSpeed = moveSpeed * ((100f - activeSlowPercent) / 100f);
        yield return new WaitForSeconds(duration); currentSpeed = moveSpeed; activeSlowPercent = 0f;
    }

    IEnumerator StunRoutine(float duration) { isStunned = true; yield return new WaitForSeconds(duration); isStunned = false; }

    public void TakeDamage(float amount, Vector3 hitWorldPosition)
    {
        if (isDead || isInvincible || (isStealth && !isDetected)) return;

        float finalDamage = amount;
        if (currentDefense > 0)
        {
            finalDamage = Mathf.Max(1f, amount - 1f); currentDefense = Mathf.Max(0, currentDefense - 1);
            if (shieldRenderer != null && shieldRuntimeMaterial == null) shieldRuntimeMaterial = shieldRenderer.material;

            if (shieldGameObject != null)
            {
                Vector3 localPos = shieldGameObject.transform.InverseTransformPoint(hitWorldPosition);
                int idx = hitIndex % MAX_HITS; hitIndex++;
                hitPositions[idx] = new Vector4(localPos.x, localPos.y, localPos.z, 0f);
                hitTimes[idx] = Time.timeSinceLevelLoad;
                ApplyHitBuffer();
            }
            UpdateShieldVisual();
            if (currentDefense <= 0 && !isShieldBroken) BreakShieldSystem();
        }

        health -= finalDamage;
        if (health <= 0) Die();
    }

    public void TakeDamage(float amount) => TakeDamage(amount, transform.position + transform.up * 1.0f);

    private void BreakShieldSystem()
    {
        isShieldBroken = true;
        if (shieldGameObject != null) { if (shieldParticle != null) shieldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); shieldGameObject.SetActive(false); }
        if (shieldBreakEffect != null) Destroy(Instantiate(shieldBreakEffect, transform.position, Quaternion.identity), 2f);
    }

    private void UpdateShieldVisual()
    {
        if (maxDefense <= 0 || shieldRuntimeMaterial == null) return;
        float shieldRatio = (float)currentDefense / maxDefense;
        if (shieldRuntimeMaterial.HasProperty(shieldShaderObject.PropertyID)) shieldRuntimeMaterial.SetFloat(shieldShaderObject.PropertyID, shieldRatio);
    }

    private void ApplyHitBuffer()
    {
        if (shieldRuntimeMaterial == null) return;
        shieldRuntimeMaterial.SetVectorArray(ID_HitPos, hitPositions); shieldRuntimeMaterial.SetFloatArray(ID_HitTime, hitTimes);
    }

    public void SetStealthVisual(Color targetColor, float alpha)
    {
        if (allRenderers == null) return;
        foreach (Renderer r in allRenderers)
        {
            if (shieldRenderer != null && r == shieldRenderer) continue;
            foreach (Material mat in r.sharedMaterials)
            {
                if (mat != null && mat.HasProperty(shaderColorName)) { Color c = targetColor; c.a = alpha; mat.SetColor(shaderColorName, c); }
            }
            r.shadowCastingMode = alpha <= 0.1f ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    public void OnDetected() { if (!isStealth || isDetected) return; isDetected = true; SetStealthVisual(Color.red, 0.5f); }
    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (MoneyManager.instance != null)
            MoneyManager.instance.AddMoney(moneyValue);

        // DissolveScript가 붙어있으면 페이드 아웃 사망 연출
        DissolveScript dissolve = GetComponent<DissolveScript>();
        if (dissolve != null)
        {
            dissolve.StartDeath();
            return; // Destroy는 DissolveScript 내부에서 처리
        }

        // SimpleNeonDeath가 붙어있으면 파티클 사망 연출
        SimpleNeonDeath neonDeath = GetComponent<SimpleNeonDeath>();
        if (neonDeath != null)
        {
            neonDeath.OnDeath();
            return; // Destroy는 SimpleNeonDeath 내부에서 처리
        }

        // 둘 다 없으면 즉시 삭제
        Destroy(gameObject);
    }
}