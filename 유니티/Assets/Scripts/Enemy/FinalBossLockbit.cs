using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(BossDiamondMovement))]
public class FinalBossLockbit : MonoBehaviour
{
    [Header("최종 보스 ID")]
    [SerializeField] private int bossID = 20052;

    [Header("중간 보스 차원문 소환 (HP 50%에서 한 번)")]
    [SerializeField] private int malloxID = 20051;
    [SerializeField] private float phase2HealthPercent = 50f;

    [Header("최종 보스 제한시간 (초)")]
    [SerializeField, Min(1f)] private float bossTimeLimit = 180f;
    public float RemainingBossTime { get; private set; }

    [Header("타워 영구 락다운 스킬")]
    [SerializeField, Min(0f)] private float firstSkillDelay = 4f;
    [SerializeField, Min(0.1f)] private float skillCooldown = 45f;
    [SerializeField] private bool showDebugLog = true;

    private Enemy enemyStats;
    private BossAnimation bossAnimation;
    private bool phase2Triggered;
    private bool battleStarted;
    private bool resultHandled;
    [Header("보스 사망 연출 대기")]
    [SerializeField, Min(0f)] private float victoryDelay = 1.5f;

    private void Awake()
    {
        enemyStats = GetComponent<Enemy>();
        bossAnimation = GetComponent<BossAnimation>();
        if (enemyStats != null) enemyStats.enemyID = bossID;
    }

    private IEnumerator Start()
    {
        // Enemy.Start에서 CSV 스탯을 로드한 다음 보스 타이머를 시작합니다.
        yield return null;
        if (enemyStats == null || enemyStats.maxHealth <= 0f)
        {
            Debug.LogError("[LOCKBIT] CSV 체력이 초기화되지 않았습니다.", this);
            yield break;
        }
        RemainingBossTime = bossTimeLimit;
        battleStarted = true;
        if (bossAnimation != null) bossAnimation.PlayRoar();
        if (showDebugLog) Debug.Log($"[LOCKBIT] 보스전 시작! 제한시간: {bossTimeLimit}초.", this);
        StartCoroutine(LockbitSkillLoop());
    }

    private void Update()
    {
        if (!battleStarted || resultHandled || enemyStats == null) return;
        GameManager gm = GameManager.instance;
        if (gm == null || gm.isGameOver) return;

        // 보스 사망과 시간 종료가 같은 프레임이면 보스 처치를 우선합니다.
        if (enemyStats.IsDeadCheck() || enemyStats.health <= 0f)
        {
            resultHandled = true;
            StartCoroutine(CompleteBossBattle());
            return;
        }

        if (!phase2Triggered && enemyStats.health <= enemyStats.maxHealth * phase2HealthPercent / 100f)
            TriggerPhase2();

        RemainingBossTime = Mathf.Max(0f, RemainingBossTime - Time.deltaTime);
        if (RemainingBossTime <= 0f)
        {
            resultHandled = true;
            Debug.LogWarning("[LOCKBIT] 제한시간 초과! 게임 오버.", this);
            gm.TriggerGameOver();
        }
    }

    private IEnumerator CompleteBossBattle()
    {
        // 사망 애니메이션이 재생된 뒤 승리 화면을 보여줍니다.
        Debug.Log("[LOCKBIT] 제한시간 안에 처치 성공! 사망 연출 후 클리어", this);
        yield return new WaitForSeconds(Mathf.Max(0f, victoryDelay));
        if (GameManager.instance == null || GameManager.instance.isGameOver) yield break;
        if (WaveManager.Instance != null)
            WaveManager.Instance.OnFinalBossDefeated();
        GameManager.instance.TriggerStageClear();
    }

    private void TriggerPhase2()
    {
        phase2Triggered = true;
        if (bossAnimation != null) bossAnimation.PlayPhase2();
        SpawnMalloxAtRandomPortal();
    }

    private void SpawnMalloxAtRandomPortal()
    {
        Waypoints waypointSystem = Waypoints.Instance;
        if (waypointSystem == null) waypointSystem = FindFirstObjectByType<Waypoints>();
        if (waypointSystem == null || waypointSystem.enemyPrefabs == null)
        {
            Debug.LogError("[LOCKBIT] 스테이지 3 Waypoints가 없습니다.", this);
            return;
        }

        bool found = false;
        foreach (GameObject prefab in waypointSystem.enemyPrefabs)
        {
            Enemy e = prefab != null ? prefab.GetComponent<Enemy>() : null;
            if (e != null && e.enemyID == malloxID) { found = true; break; }
        }
        if (!found)
        {
            Debug.LogError($"[LOCKBIT] MALLOX 프리팹 ID {malloxID}이 스테이지 3 Waypoints에 등록되지 않았습니다.", this);
            return;
        }
        int path = Random.Range(0, 2);
        Transform[] points = path == 0 ? Waypoints.path1Points : Waypoints.path2Points;
        if (points == null || points.Length < 2 || points[0] == null)
        {
            Debug.LogError($"[LOCKBIT] 차원문 {(path == 0 ? "A" : "B")} 경로가 설정되지 않았습니다.", this);
            return;
        }
        // 차원문 위치는 Waypoints.spawnPoints[0/1]을 사용합니다.
        waypointSystem.SpawnEnemy(malloxID, path);
        if (showDebugLog) Debug.Log($"[LOCKBIT] MALLOX 1마리 소환 요청. 차원문 {(path == 0 ? "A" : "B")}.", this);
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
        if (resultHandled || enemyStats == null || enemyStats.IsDeadCheck()) return;
        Turret[] allTurrets = FindObjectsByType<Turret>(FindObjectsSortMode.None);
        List<Turret> candidates = new List<Turret>();
        foreach (Turret turret in allTurrets)
        {
            if (turret != null && turret.isActiveAndEnabled && !turret.isLockedDown)
                candidates.Add(turret);
        }
        if (candidates.Count == 0) return;
        if (bossAnimation != null) bossAnimation.PlaySkill();
        Turret target = candidates[Random.Range(0, candidates.Count)];
        target.ApplyPermanentLockdown();
        if (showDebugLog) Debug.Log($"[LOCKBIT] 영구 락다운 대상: {target.name}", this);
    }
}
