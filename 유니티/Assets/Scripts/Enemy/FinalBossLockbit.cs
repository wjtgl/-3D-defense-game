using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의 : 최종보스 LOCKBIT (ID: 20052)의 커널 해킹 락다운 공격 및 헬게이트 구역 오케스트레이터
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(MonsterMovement))]
public class FinalBossLockbit : MonoBehaviour
{
    private Enemy enemyStats;
    private MonsterMovement movement;

    private bool phase2Triggered = false;

    void Awake()
    {
        enemyStats = GetComponent<Enemy>();
        movement = GetComponent<MonsterMovement>();

        if (enemyStats != null) enemyStats.enemyID = 20052;
    }

    void Start()
    {
        Debug.LogError($"<color=red><b>[FINAL-BOSS APPEAR]</b></color> 최종 레이드 보스 LOCKBIT가 전장에 강림했습니다!");
        StartCoroutine(LockbitSkillLoop());
    }

    void Update()
    {
        if (enemyStats == null || enemyStats.health <= 0) return;

        float hpPercent = (enemyStats.health / enemyStats.maxHealth) * 100f;
        if (hpPercent <= 50f && !phase2Triggered)
        {
            TriggerPhase2();
        }
    }

    void TriggerPhase2()
    {
        phase2Triggered = true;
        Debug.LogError($"<color=red><b>[LOCKBIT PHASE 2]</b></color> 방화벽 파괴 완료! 중간 보스 <color=yellow>MALLOX</color>를 등 뒤로 실시간 복제 구원 스폰합니다!");
        SpawnMalloxGuard();
    }

    void SpawnMalloxGuard()
    {
        Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
        if (waveSystem == null || waveSystem.enemyPrefabs == null || movement == null) return;

        GameObject malloxPrefab = null;
        foreach (GameObject prefab in waveSystem.enemyPrefabs)
        {
            Enemy e = prefab.GetComponent<Enemy>();
            if (e != null && e.enemyID == 20051) { malloxPrefab = prefab; break; }
        }

        if (malloxPrefab != null)
        {
            // ★ [버그 수정 구역]: 보스 등 뒤 배치 시, 내비메쉬가 주행 경로를 상실하지 않도록 거리를 최적화합니다.
            Vector3 spawnPos = transform.position - transform.forward * 1.0f;
            GameObject subBoss = Instantiate(malloxPrefab, spawnPos, transform.rotation);

            subBoss.GetComponent<Enemy>().enemyID = 20051;

            // 소환된 중간 보스의 주행 엔진을 락온합니다.
            MonsterMovement subBossMove = subBoss.GetComponent<MonsterMovement>();
            NavMeshAgent subBossAgent = subBoss.GetComponent<NavMeshAgent>();

            if (subBossMove != null)
            {
                // 보스가 달리고 있던 레일 노선 인덱스(0 또는 1)를 복사합니다.
                subBossMove.pathIndex = movement.pathIndex;

                // ★ [탈선 박멸]: 구식 웨이포인트 강제 동기화 뇌절을 싹 제거하고, 
                // 수선된 안전 스타트 루틴을 탈 수 있도록 초기화 스파크를 튀겨줍니다.
                subBoss.SetActive(false);
                subBoss.SetActive(true);

                // 파란색 선로 정중앙 바닥에 찰떡같이 고정 도킹(Warp) 시켜서 순간이동 및 속도 튀기 버그를 원천 봉쇄합니다.
                if (subBossAgent != null && subBossAgent.isOnNavMesh)
                {
                    subBossAgent.Warp(spawnPos);
                }
            }
        }
    }

    IEnumerator LockbitSkillLoop()
    {
        yield return new WaitForSeconds(4f);

        while (enemyStats != null && enemyStats.health > 0)
        {
            CastPermanentLockdown();
            yield return new WaitForSeconds(45f); // 스킬 60009 쿨타임 주기 적용
        }
    }

    void CastPermanentLockdown()
    {
        Turret[] allTurrets = FindObjectsByType<Turret>(FindObjectsSortMode.None);
        List<Turret> targetCandidates = new List<Turret>();

        foreach (Turret t in allTurrets)
        {
            if (t != null && !t.isLockedDown) targetCandidates.Add(t);
        }

        if (targetCandidates.Count > 0)
        {
            Turret randomTarget = targetCandidates[UnityEngine.Random.Range(0, targetCandidates.Count)];
            randomTarget.ApplyPermanentLockdown();
            Debug.LogError($"<color=red><b>[LOCKBIT LOCKDOWN]</b></color> 영구 정지 타격 성공 ➡️ 대상 타워: {randomTarget.gameObject.name}");
        }
    }
}