using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Stage 3 LOCKBIT(20052): HP 50% at most once successfully summons MALLOX(20051).
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(BossDiamondMovement))]
public class FinalBossLockbit : MonoBehaviour
{
    [Header("Boss ID")]
    [SerializeField] private int bossID = 20052;

    [Header("Mid-boss portal spawn (once at 50% HP)")]
    [SerializeField] private int malloxID = 20051;
    [SerializeField, Range(0f, 100f)] private float phase2HealthPercent = 50f;
    [Tooltip("If a portal or NavMesh spawn fails, retry after this delay. Does not duplicate successful summons.")]
    [SerializeField, Min(0.5f)] private float phase2RetryInterval = 3f;

    [Header("Boss fight timer")]
    [SerializeField, Min(1f)] private float bossTimeLimit = 180f;
    public float RemainingBossTime { get; private set; }

    [Header("Permanent lockdown")]
    [SerializeField, Min(0f)] private float firstSkillDelay = 4f;
    [SerializeField, Min(0.1f)] private float skillCooldown = 45f;
    [SerializeField] private bool showDebugLog = true;

    private Enemy enemyStats;
    private BossAnimation bossAnimation;
    private bool phase2Triggered;
    private float nextPhase2RetryTime;
    private bool battleStarted;
    private bool resultHandled;

    public bool BattleStarted => battleStarted && !resultHandled;

    private void Awake()
    {
        enemyStats = GetComponent<Enemy>();
        bossAnimation = GetComponent<BossAnimation>();
        if (enemyStats != null)
            enemyStats.enemyID = bossID;
    }

    private IEnumerator Start()
    {
        // Enemy.Start first loads maxHealth/health from CSV.
        yield return null;

        if (enemyStats == null || enemyStats.maxHealth <= 0f)
        {
            Debug.LogError("[LOCKBIT] Enemy CSV HP not ready; final boss battle cannot start.", this);
            yield break;
        }

        GameManager gm = GameManager.instance;
        if (gm == null || gm.isGameOver)
        {
            Debug.LogError("[LOCKBIT] GameManager missing or game is over.", this);
            yield break;
        }

        RemainingBossTime = ResolveBossTimeLimit();
        battleStarted = true;
        nextPhase2RetryTime = 0f;

        if (bossAnimation != null)
            bossAnimation.PlayRoar();

        if (showDebugLog)
            Debug.Log($"[LOCKBIT] Battle begins; HP={enemyStats.health:F1}/{enemyStats.maxHealth:F1}, " +
                      $"phase 2 threshold={phase2HealthPercent:F1}%, timer={RemainingBossTime:F1}s", this);
        StartCoroutine(LockbitSkillLoop());
    }

    private void Update()
    {
        if (!battleStarted || resultHandled || enemyStats == null)
            return;

        GameManager gm = GameManager.instance;
        if (gm == null || gm.isGameOver)
            return;

        // A dead boss clears the stage even on the final frame.
        if (enemyStats.IsDeadCheck() || enemyStats.health <= 0f)
        {
            CompleteBossBattle();
            return;
        }

        // Only mark phase 2 as completed once a real MALLOX is instantiated.
        if (!phase2Triggered && enemyStats.maxHealth > 0f &&
            enemyStats.health / enemyStats.maxHealth <= Mathf.Clamp(phase2HealthPercent, 0f, 100f) / 100f &&
            Time.time >= nextPhase2RetryTime)
        {
            nextPhase2RetryTime = Time.time + Mathf.Max(0.5f, phase2RetryInterval);
            float hpPercent = 100f * enemyStats.health / enemyStats.maxHealth;
            Debug.Log($"[LOCKBIT] HP {hpPercent:F1}% <= {phase2HealthPercent:F1}% : trying to summon MALLOX({malloxID})", this);

            if (TrySummonMalloxAtRandomPortal())
            {
                phase2Triggered = true;
                if (bossAnimation != null)
                    bossAnimation.PlayPhase2();
                Debug.Log("[LOCKBIT] Phase 2 success: exactly one MALLOX summoned.", this);
            }
            else
            {
                Debug.LogWarning($"[LOCKBIT] Phase 2 summon failed; retrying in {phase2RetryInterval:F1}s. " +
                                 "See preceding [LOCKBIT]/[Waypoints] errors for the missing prefab, path, or NavMesh.", this);
            }
        }

        // Boss countdown begins only after this object was created.
        RemainingBossTime = Mathf.Max(0f, RemainingBossTime - Time.deltaTime);
        if (RemainingBossTime <= 0f)
            OnWaveTimerExpired();
    }

    private float ResolveBossTimeLimit()
    {
        float fallback = Mathf.Max(1f, bossTimeLimit);
        GameManager gm = GameManager.instance;
        if (gm == null || gm.currentStageID != 40002)
            return fallback;

        if (DataManager.instance == null || DataManager.instance.waveTable == null)
        {
            Debug.LogWarning($"[LOCKBIT] CSV not found, fallback timer={fallback:F1}s", this);
            return fallback;
        }

        foreach (WaveData wave in DataManager.instance.waveTable)
        {
            if (wave.Stage_ID == 40002 && wave.Enemy_ID == bossID && wave.Wave_Time > 0f)
                return wave.Wave_Time;
        }
        Debug.LogWarning($"[LOCKBIT] Wave_Time for Enemy {bossID} not found, fallback timer={fallback:F1}s", this);
        return fallback;
    }

    // Compatibility with older WaveManager versions. FinalBossLockbit owns its timer.
    public void SetWaveTimerRemaining(float seconds)
    {
    }

    public void OnWaveTimerExpired()
    {
        if (resultHandled || !battleStarted)
            return;

        GameManager gm = GameManager.instance;
        if (gm == null || gm.isGameOver)
            return;

        if (enemyStats != null && (enemyStats.IsDeadCheck() || enemyStats.health <= 0f))
        {
            CompleteBossBattle();
            return;
        }

        RemainingBossTime = 0f;
        resultHandled = true;
        battleStarted = false;
        Debug.LogWarning("[LOCKBIT] Timer expired while boss alive -> DefeatScreen", this);
        gm.TriggerGameOver();
    }

    private void CompleteBossBattle()
    {
        if (resultHandled)
            return;

        GameManager gm = GameManager.instance;
        if (gm == null || gm.isGameOver)
            return;

        resultHandled = true;
        battleStarted = false;
        SaveBossClearRecord();
        Debug.Log("[LOCKBIT] Boss defeated -> VictoryScreen", this);
        gm.TriggerStageClear();
    }

    private void SaveBossClearRecord()
    {
        if (WaveManager.Instance == null)
            return;

        float elapsed = WaveManager.Instance.ElapsedTime;
        if (elapsed <= 0f)
            return;

        string key = $"BestTime_{SceneManager.GetActiveScene().name}";
        float previousBest = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (elapsed < previousBest)
        {
            PlayerPrefs.SetFloat(key, elapsed);
            PlayerPrefs.Save();
        }
    }

    private void OnDestroy()
    {
        if (!Application.isPlaying || !battleStarted || resultHandled || enemyStats == null)
            return;
        if (!enemyStats.IsDeadCheck() && enemyStats.health > 0f)
            return;
        CompleteBossBattle();
    }

    private bool TrySummonMalloxAtRandomPortal()
    {
        Waypoints waypointSystem = Waypoints.Instance;
        if (waypointSystem == null || waypointSystem.gameObject.scene != gameObject.scene)
        {
            waypointSystem = null;
            foreach (Waypoints candidate in FindObjectsByType<Waypoints>(FindObjectsSortMode.None))
            {
                if (candidate != null && candidate.isActiveAndEnabled &&
                    candidate.gameObject.scene == gameObject.scene)
                {
                    waypointSystem = candidate;
                    break;
                }
            }
        }

        if (waypointSystem == null || !waypointSystem.isActiveAndEnabled)
        {
            Debug.LogError("[LOCKBIT] Active Stage 3 Waypoints not found in the boss scene.", this);
            return false;
        }

        if (waypointSystem.enemyPrefabs == null)
        {
            Debug.LogError("[LOCKBIT] Waypoints.enemyPrefabs is not assigned.", waypointSystem);
            return false;
        }

        GameObject malloxPrefab = null;
        foreach (GameObject prefab in waypointSystem.enemyPrefabs)
        {
            if (prefab == null)
                continue;
            Enemy prefabEnemy = prefab.GetComponent<Enemy>();
            if (prefabEnemy != null && prefabEnemy.enemyID == malloxID)
            {
                malloxPrefab = prefab;
                break;
            }
        }
        if (malloxPrefab == null)
        {
            Debug.LogError($"[LOCKBIT] MALLOX ID {malloxID} prefab is missing from the Stage 3 Waypoints.enemyPrefabs array.", waypointSystem);
            return false;
        }

        if (malloxPrefab.GetComponent<MonsterMovement>() == null ||
            malloxPrefab.GetComponent<MonsterMovement_Stage2>() != null)
        {
            Debug.LogError("[LOCKBIT] MALLOX prefab requires MonsterMovement only (not MonsterMovement_Stage2) in Stage 3.", malloxPrefab);
            return false;
        }

        // The Stage 3 Waypoints singleton initializes these static A/B paths in Awake.
        int firstPath = Random.Range(0, 2);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int pathIndex = attempt == 0 ? firstPath : 1 - firstPath;
            Transform[] path = pathIndex == 0 ? Waypoints.path1Points : Waypoints.path2Points;
            if (path == null || path.Length < 2 || path[0] == null)
            {
                Debug.LogWarning($"[LOCKBIT] Portal {(pathIndex == 0 ? "A" : "B")} has fewer than 2 valid route points.", waypointSystem);
                continue;
            }

            int before = CountMalloxInScene();
            // The existing Waypoints.SpawnEnemy is void and performs synchronous Instantiate.
            // Compare instances to determine actual success, not merely whether called.
            waypointSystem.SpawnEnemy(malloxID, pathIndex);
            int after = CountMalloxInScene();
            if (after > before)
            {
                Debug.Log($"[LOCKBIT] MALLOX({malloxID}) spawned at portal {(pathIndex == 0 ? "A" : "B")}, " +
                          $"HP={enemyStats.health:F1}/{enemyStats.maxHealth:F1}", this);
                return true;
            }

            Debug.LogWarning($"[LOCKBIT] SpawnEnemy({malloxID}, {pathIndex}) returned without creating MALLOX. " +
                             "Check [Waypoints] errors. Trying another portal.", waypointSystem);
        }
        return false;
    }

    private int CountMalloxInScene()
    {
        int count = 0;
        foreach (Enemy item in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (item != null && item.gameObject.scene == gameObject.scene && item.enemyID == malloxID)
                count++;
        }
        return count;
    }

    private IEnumerator LockbitSkillLoop()
    {
        yield return new WaitForSeconds(firstSkillDelay);
        while (enemyStats != null && !enemyStats.IsDeadCheck() && !resultHandled)
        {
            CastPermanentLockdown();
            yield return new WaitForSeconds(skillCooldown);
        }
    }

    private void CastPermanentLockdown()
    {
        if (resultHandled || enemyStats == null || enemyStats.IsDeadCheck())
            return;

        Turret[] turrets = FindObjectsByType<Turret>(FindObjectsSortMode.None);
        List<Turret> candidates = new List<Turret>();
        foreach (Turret turret in turrets)
        {
            if (turret != null && turret.isActiveAndEnabled && !turret.isLockedDown)
                candidates.Add(turret);
        }
        if (candidates.Count == 0)
            return;

        if (bossAnimation != null)
            bossAnimation.PlaySkill();

        Turret target = candidates[Random.Range(0, candidates.Count)];
        target.ApplyPermanentLockdown();
        if (showDebugLog)
            Debug.Log($"[LOCKBIT] Permanent lockdown: {target.name}", this);
    }
}
