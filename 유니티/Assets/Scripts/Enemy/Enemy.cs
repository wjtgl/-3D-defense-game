using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ── ★ 실드 라이프 비주얼 연동 구조체 정의 ──
[Serializable]
public struct ShieldShaderObject
{
    public string propertyName; private int? _propertyID;
    public int PropertyID { get { if (_propertyID == null) { if (string.IsNullOrEmpty(propertyName)) propertyName = "_Life"; _propertyID = Shader.PropertyToID(propertyName); } return _propertyID.Value; } }
}

public class Enemy : MonoBehaviour
{
    [Header("데이터 설정 (CSV ID)")]
    public int enemyID;

    [Header("실시간 상태 스탯")]
    public string enemyName; public float health; public float maxHealth; public float moveSpeed;
    public float currentSpeed; public int moneyValue; public int baseDamage;
    public int maxDefense; public int currentDefense;

    [Header("특수 상태 플래그")]
    public bool isAir; public bool isStealth; public bool isDetected; public bool debuffImmune; public bool isInvincible = false;

    [Header("실드 비주얼 세팅")]
    public GameObject shieldGameObject; public GameObject shieldBreakEffect;
    [SerializeField] private ShieldShaderObject shieldShaderObject;

    public bool isStunned = false; private float activeSlowPercent = 0f;
    private Coroutine slowCoroutine; private Coroutine stunCoroutine;
    private bool isEvolvable = false; private int enmEvoID = -1;

    // 외부 보스 및 시스템 연동용 공개 플래그
    public bool hasEvolved = false;

    // 중복 소환 차단 방어선 플래그
    private bool isMinionSpawned = false;

    private Renderer[] allRenderers; private Renderer shieldRenderer; private ParticleSystem shieldParticle;
    private Material shieldRuntimeMaterial; private const string shaderColorName = "_Color";
    private bool isDead = false; private bool isShieldBroken = false;

    private const int MAX_HITS = 6; private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS]; private int hitIndex = 0;

    private static readonly int ID_HitPos = Shader.PropertyToID("_HitPos");
    private static readonly int ID_HitTime = Shader.PropertyToID("_HitTime");

    public bool IsMidBoss => enemyID == 20051;
    public bool IsFinalBoss => enemyID == 20052;
    public bool IsBoss => IsMidBoss || IsFinalBoss;

    void Awake()
    {
        if (shieldGameObject != null)
        {
            shieldRenderer = shieldGameObject.GetComponent<Renderer>() ?? shieldGameObject.GetComponentInChildren<Renderer>(true);
            shieldParticle = shieldGameObject.GetComponentInChildren<ParticleSystem>(true);
        }
        allRenderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < MAX_HITS; i++) { hitPositions[i] = new Vector4(0, 1.8f, 0, 0); hitTimes[i] = -999f; }
    }

    void Start() => ApplyDataFromTable();

    void ApplyDataFromTable()
    {
        if (DataManager.instance == null) return;
        EnemyData data = DataManager.instance.enemyTable.Find(x => x.ID == enemyID);
        if (data == null) return;

        enemyName = data.Enemy_Name; health = data.HP; maxHealth = data.HP;

        // ★ [기획 보정 완치선]: CSV 엑셀에 기획자님이 작성하신 속도 수치(예: 1.0, 1.5)를 소수점 왜곡 없이 정직하게 1:1로 주입합니다.
        moveSpeed = data.Move_Speed;
        currentSpeed = moveSpeed;

        moneyValue = data.Kill_Reward; isAir = data.Is_Air; isStealth = data.Is_Stealth;
        debuffImmune = data.Debuff_Immune; maxDefense = data.Shield; currentDefense = maxDefense;
        baseDamage = data.ENM_DMG; isEvolvable = data.Is_Evolvable; enmEvoID = data.ENM_EVO;

        if (isEvolvable && enmEvoID >= 2001) StartCoroutine(CheckEvolutionTrigger());
        if (maxDefense > 0 && shieldGameObject != null) { isShieldBroken = false; shieldGameObject.SetActive(true); if (shieldParticle != null) shieldParticle.Play(); }
        isDetected = !isStealth; SetStealthVisual(Color.white, isStealth ? 0f : 1f);
        gameObject.name = enemyName;
    }

    /// <summary>
    /// ★ 일반 유닛 진화 루프 엔진
    /// </summary>
    IEnumerator CheckEvolutionTrigger()
    {
        if (DataManager.instance == null || DataManager.instance.evolveTable == null) yield break;
        EvolveData evoData = DataManager.instance.evolveTable.Find(x => x.ID == enmEvoID);
        if (evoData == null) yield break;

        yield return new WaitForSeconds(evoData.Trigger_Time);
        MonsterMovement movement = GetComponent<MonsterMovement>();

        while (!isDead)
        {
            if (GameManager.instance != null && GameManager.instance.currentWaveID >= evoData.Trigger_Wave)
            {
                hasEvolved = true;
                switch (evoData.Gimmick_Type)
                {
                    case 1: // 웜 탈피 대쉬 분열 기믹 구역
                        Vector3 dashStartPos = transform.position;
                        Quaternion dashStartRot = transform.rotation;
                        float savedHP = this.health;

                        if (movement != null) movement.TriggerDash(4.5f, 0.4f);

                        float hpRatio = evoData.Param_2 > 0f ? evoData.Param_2 : 1f;
                        this.health = Mathf.Min(this.maxHealth, this.maxHealth * hpRatio);

                        if (!isMinionSpawned && evoData.Spawn_Enemy_ID > 0 && evoData.Spawn_Count > 0)
                        {
                            isMinionSpawned = true;

                            Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
                            GameObject prefab = Array.Find(waveSystem.enemyPrefabs, p => p.GetComponent<Enemy>().enemyID == evoData.Spawn_Enemy_ID);
                            if (prefab != null)
                            {
                                for (int i = 0; i < evoData.Spawn_Count; i++)
                                {
                                    GameObject child = Instantiate(prefab, dashStartPos, dashStartRot);
                                    Enemy cEnemy = child.GetComponent<Enemy>();
                                    if (cEnemy != null)
                                    {
                                        cEnemy.enemyID = evoData.Spawn_Enemy_ID;
                                        cEnemy.hasEvolved = true;
                                        cEnemy.health = savedHP;
                                    }

                                    MonsterMovement childMove = child.GetComponent<MonsterMovement>();
                                    NavMeshAgent childAgent = child.GetComponent<NavMeshAgent>();

                                    if (childMove != null)
                                    {
                                        childMove.pathIndex = (movement != null) ? movement.pathIndex : 0;
                                        child.SetActive(false);
                                        child.SetActive(true);

                                        if (childAgent != null && childAgent.gameObject.activeInHierarchy)
                                        {
                                            childAgent.Warp(dashStartPos);
                                        }
                                    }
                                }
                            }
                        }
                        break;

                    case 2: // 이뮤터블 실드 복구 무적
                        float shieldRatio = evoData.Param_2 > 0f ? evoData.Param_2 : 1f;
                        currentDefense = Mathf.Min(maxDefense, currentDefense + Mathf.RoundToInt(maxDefense * shieldRatio));
                        if (currentDefense > 0 && shieldGameObject != null) { isShieldBroken = false; shieldGameObject.SetActive(true); if (shieldParticle != null) shieldParticle.Play(); UpdateShieldVisual(); }
                        StartCoroutine(EvolveInvincibleRoutine(evoData.Param_1));
                        break;

                    case 3: // 언디텍티드 은신 및 디버프 면역 스위칭
                        StartCoroutine(EvolveStealthRoutine(evoData.Param_1, Mathf.Approximately(evoData.Param_2, 1f)));
                        break;
                }
            }
            yield return new WaitForSeconds(evoData.Cooldown > 0 ? evoData.Cooldown : 5f);
        }
    }

    IEnumerator EvolveInvincibleRoutine(float dur) { isInvincible = true; yield return new WaitForSeconds(dur); isInvincible = false; }
    IEnumerator EvolveStealthRoutine(float dur, bool immune)
    {
        isStealth = true; isDetected = false; bool orig = debuffImmune; if (immune) { debuffImmune = true; isStunned = false; currentSpeed = moveSpeed; activeSlowPercent = 0f; }
        SetStealthVisual(Color.gray, 0.25f); yield return new WaitForSeconds(dur);
        isStealth = false; isDetected = true; debuffImmune = orig; SetStealthVisual(Color.white, 1.0f);
    }

    public float GetCurrentSpeed() => isStunned ? 0f : currentSpeed;
    public void ApplySkillDebuff(int skillID)
    {
        if (debuffImmune || isInvincible || DataManager.instance == null) return;
        SkillData skill = DataManager.instance.skillTable.Find(x => x.ID == skillID); if (skill == null) return;
        if (skill.Skill_Type == 1) { if (slowCoroutine != null) StopCoroutine(slowCoroutine); slowCoroutine = StartCoroutine(SlowRoutine(skill.Slow_percent, skill.Debuff_Duration)); }
        else if (skill.Skill_Type == 2) { if (stunCoroutine != null) StopCoroutine(stunCoroutine); stunCoroutine = StartCoroutine(StunRoutine(skill.Debuff_Duration)); }
    }

    IEnumerator SlowRoutine(float pct, float dur) { activeSlowPercent = pct; currentSpeed = moveSpeed * ((100f - activeSlowPercent) / 100f); yield return new WaitForSeconds(dur); currentSpeed = moveSpeed; activeSlowPercent = 0f; }
    IEnumerator StunRoutine(float dur) { isStunned = true; yield return new WaitForSeconds(dur); isStunned = false; }

    public void TakeDamage(float amount, Vector3 hitPos)
    {
        if (isDead || isInvincible || (isStealth && !isDetected)) return;
        if (currentDefense > 0)
        {
            amount = Mathf.Max(1f, amount - 1f); currentDefense = Mathf.Max(0, currentDefense - 1);
            if (shieldRenderer != null && shieldRuntimeMaterial == null) shieldRuntimeMaterial = shieldRenderer.material;
            if (shieldGameObject != null) { Vector3 lp = shieldGameObject.transform.InverseTransformPoint(hitPos); int idx = hitIndex % MAX_HITS; hitIndex++; hitPositions[idx] = new Vector4(lp.x, lp.y, lp.z, 0f); hitTimes[idx] = Time.timeSinceLevelLoad; ApplyHitBuffer(); }
            UpdateShieldVisual(); if (currentDefense <= 0 && !isShieldBroken) BreakShieldSystem();
        }
        health -= amount; if (health <= 0) Die();
    }

    private void BreakShieldSystem() { isShieldBroken = true; if (shieldGameObject != null) { if (shieldParticle != null) shieldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); shieldGameObject.SetActive(false); } if (shieldBreakEffect != null) Destroy(Instantiate(shieldBreakEffect, transform.position, Quaternion.identity), 2f); }
    private void UpdateShieldVisual() { if (maxDefense <= 0 || shieldRuntimeMaterial == null) return; shieldRuntimeMaterial.SetFloat(shieldShaderObject.PropertyID, (float)currentDefense / maxDefense); }
    private void ApplyHitBuffer() { if (shieldRuntimeMaterial != null) { shieldRuntimeMaterial.SetVectorArray(ID_HitPos, hitPositions); shieldRuntimeMaterial.SetFloatArray(ID_HitTime, hitTimes); } }
    public void SetStealthVisual(Color col, float a) { if (allRenderers == null) return; foreach (var r in allRenderers) { if (shieldRenderer != null && r == shieldRenderer) continue; foreach (var m in r.sharedMaterials) { if (m != null && m.HasProperty(shaderColorName)) { Color c = col; c.a = a; m.SetColor(shaderColorName, c); } } r.shadowCastingMode = a <= 0.1f ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; } }
    public void OnDetected() { if (!isStealth || isDetected) return; isDetected = true; SetStealthVisual(Color.red, 0.5f); }

    private void Die()
    {
        if (isDead) return; isDead = true;
        if (MoneyManager.instance != null) MoneyManager.instance.AddMoney(moneyValue);
        if (IsBoss) Debug.Log($"<color=cyan><b>[BOSS DEFEAT]</b></color> 보스 사냥 완수! 명예로운 클리어.");

        DissolveScript dissolve = GetComponent<DissolveScript>(); if (dissolve != null) { dissolve.StartDeath(); return; }
        SimpleNeonDeath neonDeath = GetComponent<SimpleNeonDeath>(); if (neonDeath != null) { neonDeath.OnDeath(); return; }
        Destroy(gameObject);
    }
}