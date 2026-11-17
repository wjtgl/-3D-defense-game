using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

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

    [Header("모델 회전 보정")]
    [Tooltip("실제 몬스터 모델의 Transform (비워두면 첫 번째 자식이 자동으로 지정됩니다)")]
    [SerializeField]
    private Transform targetVisualTransform;

    [Tooltip("자식 모델의 로컬 회전 각도(X/Y/Z). 예: Y=-90이면 Y축 -90도 회전")]
    public Vector3 modelCenterOffset = Vector3.zero;

    [Header("공중형 몬스터 비주얼 (20041~20043 전용)")]
    [Tooltip("CSV Is_Air가 참인 20041~20043의 모델만 위로 띄웁니다. NavMeshAgent와 루트 위치는 유지합니다.")]
    public bool enableAirVisual = true;

    [Min(0f)] public float airVisualHeight = 1.5f;
    [Min(0f)] public float airHoverAmplitude = 0.15f;
    [Min(0f)] public float airHoverFrequency = 1f;

    // 모델의 원래 로컬 위치를 기준으로 떠오르는 높이만 더합니다.
    private Vector3 originalModelLocalPosition;
    private bool hasCachedModelLocalPosition;


    [Header("실시간 상태 스탯")]
    public string enemyName;
    public float health;
    public float maxHealth;
    public float moveSpeed;
    public float currentSpeed;
    public int moneyValue;
    public int baseDamage;
    public int maxDefense;
    public int currentDefense;

    [Header("특수 상태 플래그")]
    public bool isAir;
    public bool isStealth;
    public bool isDetected;
    public bool debuffImmune;
    public bool isInvincible = false;

    [Header("실드 비주얼 세팅")]
    public GameObject shieldGameObject;
    public GameObject shieldBreakEffect;

    [SerializeField]
    private ShieldShaderObject shieldShaderObject;

    public bool isStunned = false;

    private float activeSlowPercent = 0f;

    private Coroutine slowCoroutine;
    private Coroutine stunCoroutine;

    private bool isEvolvable = false;
    private int enmEvoID = -1;

    public bool hasEvolved = false;

    private bool isMinionSpawned = false;

    private Renderer[] allRenderers;
    // 원래 Renderer 활성 상태를 보관해 은신 해제 시 안전하게 복구합니다.
    private bool[] originalRendererEnabled;
    private Renderer shieldRenderer;
    private ParticleSystem shieldParticle;
    private Material shieldRuntimeMaterial;

    private const string shaderColorName = "_Color";

    [Header("사망 애니메이션")]
    [Tooltip("EnemyAnimation의 Die 재생 후 사망 효과를 실행하기까지 기다리는 시간(초)")]
    [Min(0f)] public float deathAnimationDuration = 1.5f;

    private EnemyAnimation enemyAnimation;
    private BossAnimation bossAnimation; // 보스 전용 사망 애니메이션
    private Coroutine deathCoroutine;

    private bool isDead = false;
    private bool isShieldBroken = false;

    private const int MAX_HITS = 6;

    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS];

    private int hitIndex = 0;

    private static readonly int ID_HitPos =
        Shader.PropertyToID("_HitPos");

    private static readonly int ID_HitTime =
        Shader.PropertyToID("_HitTime");

    public bool IsMidBoss => enemyID == 20051;
    public bool IsFinalBoss => enemyID == 20052;
    public bool IsBoss => IsMidBoss || IsFinalBoss;

    public bool IsDeadCheck() => isDead;

    // =========================================================
    // 초기화 및 모델 회전 보정
    // =========================================================

    private void Awake()
    {
        // 실드 컴포넌트
        if (shieldGameObject != null)
        {
            shieldRenderer =
                shieldGameObject.GetComponent<Renderer>()
                ?? shieldGameObject.GetComponentInChildren<Renderer>(true);

            shieldParticle =
                shieldGameObject.GetComponentInChildren<ParticleSystem>(true);
        }

        // 전체 렌더러
        allRenderers = GetComponentsInChildren<Renderer>(true);
        originalRendererEnabled = new bool[allRenderers.Length];
        for (int i = 0; i < allRenderers.Length; i++)
            originalRendererEnabled[i] = allRenderers[i] != null && allRenderers[i].enabled;

        // 스폰 즉시 모델 회전 적용
        ApplyModelOffset();

        // 피격 위치 초기화
        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0, 1.8f, 0, 0);
            hitTimes[i] = -999f;
        }
    }

    private void Start()
    {
        ApplyDataFromTable();
        ApplyModelOffset(); // 데이터 로드 후 한 번 더 확실하게 고정
        UpdateAirVisual();
    }

    private void LateUpdate()
    {
        // NavMeshAgent가 붙은 루트 오브젝트는 움직이지 않고 모델 자식만 부유시킵니다.
        UpdateAirVisual();
    }

    private bool IsAirVisualTarget()
    {
        // 공중형 CSV 데이터 + 지정된 Spyware ID에만 적용합니다.
        return enableAirVisual && isAir && enemyID >= 20041 && enemyID <= 20043;
    }

    private void CacheModelLocalPosition()
    {
        if (targetVisualTransform == null || hasCachedModelLocalPosition)
            return;

        originalModelLocalPosition = targetVisualTransform.localPosition;
        hasCachedModelLocalPosition = true;
    }

    private void UpdateAirVisual()
    {
        if (targetVisualTransform == null || !hasCachedModelLocalPosition || isDead)
            return;

        if (IsAirVisualTarget())
        {
            float bob = Mathf.Sin(Time.time * Mathf.PI * 2f * airHoverFrequency) * airHoverAmplitude;
            targetVisualTransform.localPosition = originalModelLocalPosition +
                Vector3.up * (airVisualHeight + bob);
        }
        else
        {
            // 공중형이 아니면 기존 프리팹의 로컬 위치로 복구합니다.
            targetVisualTransform.localPosition = originalModelLocalPosition;
        }
    }

    // =========================================================
    // 모델 회전 보정 (기존 modelCenterOffset 직렬화 값 유지)
    // =========================================================

    public void ApplyModelOffset()
    {
        if (targetVisualTransform == null && transform.childCount > 0)
        {
            targetVisualTransform = transform.GetChild(0);
        }

        if (targetVisualTransform == null) return;

        CacheModelLocalPosition();

        // 모델 회전 보정은 기존대로 유지합니다.
        targetVisualTransform.localRotation = Quaternion.Euler(modelCenterOffset);
    }

    // 에디터에서도 로컬 회전만 적용
    private void OnValidate()
    {
        if (targetVisualTransform == null && transform.childCount > 0)
        {
            targetVisualTransform = transform.GetChild(0);
        }

        if (targetVisualTransform != null)
        {
            targetVisualTransform.localRotation = Quaternion.Euler(modelCenterOffset);
        }
    }

    // =========================================================
    // CSV 데이터 로딩
    // =========================================================

    private void ApplyDataFromTable()
    {
        if (DataManager.instance == null || DataManager.instance.enemyTable == null)
            return;

        EnemyData data =
            DataManager.instance.enemyTable.Find(x => x.ID == enemyID);

        if (data == null)
            return;

        enemyName = data.Enemy_Name;
        health = data.HP;
        maxHealth = data.HP;
        moveSpeed = data.Move_Speed;
        currentSpeed = moveSpeed;

        moneyValue = data.Kill_Reward;
        isAir = data.Is_Air;
        isStealth = data.Is_Stealth;
        debuffImmune = data.Debuff_Immune;
        maxDefense = data.Shield;
        currentDefense = maxDefense;
        baseDamage = data.ENM_DMG;
        isEvolvable = data.Is_Evolvable;
        enmEvoID = data.ENM_EVO;

        // 진화 시작
        if (isEvolvable && enmEvoID >= 2001)
        {
            StartCoroutine(CheckEvolutionTrigger());
        }

        // 실드 활성화
        if (maxDefense > 0 && shieldGameObject != null)
        {
            isShieldBroken = false;
            shieldGameObject.SetActive(true);
            if (shieldParticle != null)
                shieldParticle.Play();
        }

        // 은신 설정
        isDetected = !isStealth;
        SetStealthVisual(Color.white, isStealth ? 0f : 1f);
        gameObject.name = enemyName;

        ApplyModelOffset();
    }

    // =========================================================
    // 진화 시스템
    // =========================================================

    private IEnumerator CheckEvolutionTrigger()
    {
        if (DataManager.instance == null || DataManager.instance.evolveTable == null)
            yield break;

        EvolveData evoData =
            DataManager.instance.evolveTable.Find(x => x.ID == enmEvoID);

        if (evoData == null)
            yield break;

        yield return new WaitForSeconds(evoData.Trigger_Time);

        MonsterMovement movement = GetComponent<MonsterMovement>();
        MonsterMovement_Stage2 movementStage2 = GetComponent<MonsterMovement_Stage2>();

        while (!isDead)
        {
            if (GameManager.instance != null &&
                GameManager.instance.currentWaveID >= evoData.Trigger_Wave)
            {
                hasEvolved = true;

                switch (evoData.Gimmick_Type)
                {
                    case 1:
                        {
                            Vector3 dashStartPos = transform.position;
                            Quaternion dashStartRot = transform.rotation;
                            float savedHP = health;

                            if (movement != null)
                                movement.TriggerDash(4.5f, 0.4f);
                            else if (movementStage2 != null)
                                movementStage2.TriggerDash(4.5f, 0.4f);

                            health = Mathf.Min(
                                maxHealth,
                                maxHealth * (evoData.Param_2 > 0f ? evoData.Param_2 : 1f)
                            );

                            if (!isMinionSpawned &&
                                evoData.Spawn_Enemy_ID > 0 &&
                                evoData.Spawn_Count > 0)
                            {
                                isMinionSpawned = true;

                                string sceneName = SceneManager.GetActiveScene().name;
                                bool isStage2Scene = sceneName.Contains("Stage 2") || sceneName.Contains("Stage2");

                                if (isStage2Scene)
                                {
                                    Waypoints_Stage2 waveSystem2 = FindFirstObjectByType<Waypoints_Stage2>();
                                    if (waveSystem2 != null && waveSystem2.enemyPrefabs != null)
                                    {
                                        GameObject prefab = Array.Find(
                                            waveSystem2.enemyPrefabs,
                                            p => p != null &&
                                                 p.GetComponent<Enemy>() != null &&
                                                 p.GetComponent<Enemy>().enemyID == evoData.Spawn_Enemy_ID
                                        );

                                        if (prefab != null)
                                        {
                                            for (int i = 0; i < evoData.Spawn_Count; i++)
                                            {
                                                GameObject child = Instantiate(prefab, dashStartPos, dashStartRot);
                                                Enemy cEnemy = child.GetComponent<Enemy>();
                                                if (cEnemy != null)
                                                {
                                                    cEnemy.hasEvolved = true;
                                                    cEnemy.health = savedHP;
                                                }

                                                MonsterMovement_Stage2 childMove = child.GetComponent<MonsterMovement_Stage2>();
                                                if (childMove != null)
                                                {
                                                    childMove.pathIndex = movementStage2 != null ? movementStage2.pathIndex : 0;
                                                }
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
                                    if (waveSystem != null && waveSystem.enemyPrefabs != null)
                                    {
                                        GameObject prefab = Array.Find(
                                            waveSystem.enemyPrefabs,
                                            p => p != null &&
                                                 p.GetComponent<Enemy>() != null &&
                                                 p.GetComponent<Enemy>().enemyID == evoData.Spawn_Enemy_ID
                                        );

                                        if (prefab != null)
                                        {
                                            for (int i = 0; i < evoData.Spawn_Count; i++)
                                            {
                                                GameObject child = Instantiate(prefab, dashStartPos, dashStartRot);
                                                Enemy cEnemy = child.GetComponent<Enemy>();
                                                if (cEnemy != null)
                                                {
                                                    cEnemy.hasEvolved = true;
                                                    cEnemy.health = savedHP;
                                                }

                                                MonsterMovement childMove = child.GetComponent<MonsterMovement>();
                                                if (childMove != null)
                                                {
                                                    childMove.pathIndex = movement != null ? movement.pathIndex : 0;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            break;
                        }
                    case 2:
                        {
                            currentDefense = Mathf.Min(
                                maxDefense,
                                currentDefense + Mathf.RoundToInt(maxDefense * (evoData.Param_2 > 0f ? evoData.Param_2 : 1f))
                            );

                            if (currentDefense > 0 && shieldGameObject != null)
                            {
                                isShieldBroken = false;
                                shieldGameObject.SetActive(true);
                                if (shieldParticle != null)
                                    shieldParticle.Play();

                                UpdateShieldVisual();
                            }

                            StartCoroutine(EvolveInvincibleRoutine(evoData.Param_1));
                            break;
                        }
                    case 3:
                        {
                            StartCoroutine(
                                EvolveStealthRoutine(
                                    evoData.Param_1,
                                    Mathf.Approximately(evoData.Param_2, 1f)
                                )
                            );
                            break;
                        }
                }
            }

            yield return new WaitForSeconds(evoData.Cooldown > 0 ? evoData.Cooldown : 5f);
        }
    }

    private IEnumerator EvolveInvincibleRoutine(float dur)
    {
        isInvincible = true;
        yield return new WaitForSeconds(dur);
        isInvincible = false;
    }

    private IEnumerator EvolveStealthRoutine(float dur, bool immune)
    {
        isStealth = true;
        isDetected = false;
        bool orig = debuffImmune;

        if (immune)
        {
            debuffImmune = true;
            isStunned = false;
            currentSpeed = moveSpeed;
        }

        SetStealthVisual(Color.gray, 0.25f);
        yield return new WaitForSeconds(dur);

        isStealth = false;
        isDetected = true;
        debuffImmune = orig;
        SetStealthVisual(Color.white, 1f);
    }

    // =========================================================
    // 이동 및 디버프
    // =========================================================

    public float GetCurrentSpeed() => isStunned ? 0f : currentSpeed;

    public void ApplySkillDebuff(int skillID)
    {
        if (debuffImmune || isInvincible)
            return;

        if (DataManager.instance == null || DataManager.instance.skillTable == null)
            return;

        SkillData skill = DataManager.instance.skillTable.Find(x => x.ID == skillID);
        if (skill == null)
            return;

        if (skill.Skill_Type == 1)
        {
            if (slowCoroutine != null)
                StopCoroutine(slowCoroutine);

            slowCoroutine = StartCoroutine(SlowRoutine(skill.Slow_percent, skill.Debuff_Duration));
        }
        else if (skill.Skill_Type == 2)
        {
            if (stunCoroutine != null)
                StopCoroutine(stunCoroutine);

            stunCoroutine = StartCoroutine(StunRoutine(skill.Debuff_Duration));
        }
    }

    private IEnumerator SlowRoutine(float pct, float dur)
    {
        activeSlowPercent = pct;
        currentSpeed = moveSpeed * ((100f - activeSlowPercent) / 100f);
        yield return new WaitForSeconds(dur);
        currentSpeed = moveSpeed;
        activeSlowPercent = 0f;
        slowCoroutine = null;
    }

    private IEnumerator StunRoutine(float dur)
    {
        isStunned = true;
        yield return new WaitForSeconds(dur);
        isStunned = false;
        stunCoroutine = null;
    }

    // =========================================================
    // 데미지 처리
    // =========================================================

    public void TakeDamage(float amount, Vector3 hitPos)
    {
        if (isDead || isInvincible || (isStealth && !isDetected))
            return;

        if (currentDefense > 0)
        {
            amount = Mathf.Max(1f, amount - 1f);
            currentDefense = Mathf.Max(0, currentDefense - 1);

            if (shieldRenderer != null && shieldRuntimeMaterial == null)
            {
                shieldRuntimeMaterial = shieldRenderer.material;
            }

            if (shieldGameObject != null)
            {
                Vector3 lp = shieldGameObject.transform.InverseTransformPoint(hitPos);
                int idx = hitIndex % MAX_HITS;
                hitIndex++;

                hitPositions[idx] = new Vector4(lp.x, lp.y, lp.z, 0f);
                hitTimes[idx] = Time.timeSinceLevelLoad;
                ApplyHitBuffer();
            }

            UpdateShieldVisual();

            if (currentDefense <= 0 && !isShieldBroken)
                BreakShieldSystem();
        }

        health -= amount;

        if (health <= 0)
            Die();
    }

    // =========================================================
    // 실드 처리
    // =========================================================

    private void BreakShieldSystem()
    {
        isShieldBroken = true;

        if (shieldGameObject != null)
        {
            if (shieldParticle != null)
            {
                shieldParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            shieldGameObject.SetActive(false);
        }

        if (shieldBreakEffect != null)
        {
            Destroy(Instantiate(shieldBreakEffect, transform.position, Quaternion.identity), 2f);
        }
    }

    private void UpdateShieldVisual()
    {
        if (maxDefense <= 0 || shieldRuntimeMaterial == null)
            return;

        shieldRuntimeMaterial.SetFloat(
            shieldShaderObject.PropertyID,
            (float)currentDefense / maxDefense
        );
    }

    private void ApplyHitBuffer()
    {
        if (shieldRuntimeMaterial == null)
            return;

        shieldRuntimeMaterial.SetVectorArray(ID_HitPos, hitPositions);
        shieldRuntimeMaterial.SetFloatArray(ID_HitTime, hitTimes);
    }

    // =========================================================
    // 은신 비주얼
    // =========================================================

    public void SetStealthVisual(Color col, float a)
    {
        if (allRenderers == null)
            return;

        // 20031~20033: Opaque 셰이더에서도 확실하게 숨기도록
        // 색상 알파 대신 Renderer 자체를 끕니다.
        bool isFullStealthMonster = enemyID >= 20031 && enemyID <= 20033;
        if (isFullStealthMonster)
        {
            bool showModel = !isStealth || isDetected;

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null) continue;

                // 탐지되면 원래 켜져 있던 렌더러만 복구합니다.
                // 실드가 꺼져 있는 경우 실드 렌더러까지 켜지지 않도록 합니다.
                bool originallyEnabled = originalRendererEnabled != null &&
                                         i < originalRendererEnabled.Length &&
                                         originalRendererEnabled[i];
                bool shieldVisible = r != shieldRenderer ||
                                     (shieldGameObject != null && shieldGameObject.activeInHierarchy);

                r.enabled = showModel && originallyEnabled && shieldVisible;
            }

            return;
        }

        // 다른 몬스터의 기존 은신/색상 처리 방식은 유지합니다.
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            if (shieldRenderer != null && r == shieldRenderer) continue;

            foreach (Material m in r.sharedMaterials)
            {
                if (m != null && m.HasProperty(shaderColorName))
                {
                    Color c = col;
                    c.a = a;
                    m.SetColor(shaderColorName, c);
                }
            }

            r.shadowCastingMode = a <= 0.1f
                ? UnityEngine.Rendering.ShadowCastingMode.Off
                : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    public void OnDetected()
    {
        if (!isStealth || isDetected)
            return;

        isDetected = true;
        SetStealthVisual(Color.red, 0.5f);

        if (enemyID >= 20031 && enemyID <= 20033)
            Debug.Log($"[은신 탐지] {enemyName} (ID: {enemyID}) 모델 표시", this);
    }

    // =========================================================
    // 사망 처리
    // =========================================================

    public void Die()
    {
        // HP 0으로 죽은 몬스터에 대해서만 사망 및 골드 처리 (중복 방지)
        if (isDead)
            return;

        isDead = true;
        health = Mathf.Min(health, 0f);

        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
            slowCoroutine = null;
        }

        if (stunCoroutine != null)
        {
            StopCoroutine(stunCoroutine);
            stunCoroutine = null;
        }

        // 사망 중에는 새 진화/디버프 동작이 들어가지 않도록 상태 정리
        isStunned = false;

        MonsterMovement move = GetComponent<MonsterMovement>();
        if (move != null)
            move.enabled = false;

        MonsterMovement_Stage2 moveStage2 = GetComponent<MonsterMovement_Stage2>();
        if (moveStage2 != null)
            moveStage2.enabled = false;

        // NavMesh 상에 있는 경우만 정지 명령 실행
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            agent.enabled = false;
        }

        // 기존 처치 보상은 죽었을 때 딱 한 번 지급
        if (MoneyManager.instance != null)
            MoneyManager.instance.AddMoney(moneyValue);

        // 공통 애니메이션 담당 컴포넌트에 Die 요청
        enemyAnimation = GetComponent<EnemyAnimation>();
        bossAnimation = GetComponent<BossAnimation>();
        if (bossAnimation != null)
            bossAnimation.PlayDie();
        else if (enemyAnimation != null)
            enemyAnimation.PlayDie();

        if (deathCoroutine == null)
            deathCoroutine = StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        // EnemyAnimation이 있으면 Die 애니메이션이 보이도록 대기.
        // 이 시간은 실제 Die 클립 재생 길이에 맞게 Inspector에서 설정.
        if ((enemyAnimation != null || bossAnimation != null) && deathAnimationDuration > 0f)
            yield return new WaitForSeconds(deathAnimationDuration);

        // 기존 사망 효과들은 자체 삭제를 수행하는 방식 그대로 유지
        DissolveScript dissolve = GetComponent<DissolveScript>();
        if (dissolve != null && dissolve.enabled)
        {
            dissolve.StartDeath();
            yield break;
        }

        SimpleNeonDeath neonDeath = GetComponent<SimpleNeonDeath>();
        if (neonDeath != null && neonDeath.enabled)
        {
            neonDeath.OnDeath();
            yield break;
        }

        Destroy(gameObject);
    }
}
