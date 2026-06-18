using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의 : 중간보스 MALLOX (ID: 20051)의 스킬 및 페이즈 제어를 전담하며, 미니언 소환 시 파란선 정중앙 정속 주행을 보장하는 독립 스크립트
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(MonsterMovement))]
public class MidBossMallox : MonoBehaviour
{
    private Enemy enemyStats;
    private MonsterMovement movement;

    private bool phase2Triggered = false;

    void Awake()
    {
        enemyStats = GetComponent<Enemy>();
        movement = GetComponent<MonsterMovement>();

        if (enemyStats != null) enemyStats.enemyID = 20051;
    }

    void Start()
    {
        Debug.LogWarning($"<color=orange><b>[MID-BOSS APPEAR]</b></color> 중간 보스 MALLOX가 전장에 출현했습니다!");
        StartCoroutine(MalloxSkillLoop());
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
        enemyStats.moveSpeed *= 1.8f;
        enemyStats.currentSpeed = enemyStats.moveSpeed;
        Debug.LogWarning($"<color=orange><b>[MALLOX PHASE 2]</b></color> 체력 50% 돌입! 폭주 가속 속도 1.8배 버프 가동!");
    }

    IEnumerator MalloxSkillLoop()
    {
        yield return new WaitForSeconds(3f);

        while (enemyStats != null && enemyStats.health > 0)
        {
            float healAmount = enemyStats.maxHealth * 0.02f;
            enemyStats.health = Mathf.Min(enemyStats.maxHealth, enemyStats.health + healAmount);
            Debug.Log($"<color=green>[MALLOX 재생]</color> 자가 치유 작동: +{healAmount} HP 회복");

            CastWideStun(3f);
            SpawnMinions();

            yield return new WaitForSeconds(15f); // 스킬 60008 쿨타임 주기 적용
        }
    }

    void CastWideStun(float duration)
    {
        Turret[] allTurrets = FindObjectsByType<Turret>(FindObjectsSortMode.None);
        foreach (Turret turret in allTurrets)
        {
            if (turret != null && Vector3.Distance(transform.position, turret.transform.position) <= 8f)
            {
                turret.ApplyTowerStun(duration);
            }
        }
    }

    void SpawnMinions()
    {
        Waypoints waveSystem = FindFirstObjectByType<Waypoints>();
        if (waveSystem == null || waveSystem.enemyPrefabs == null || movement == null) return;

        GameObject minionPrefab = null;
        foreach (GameObject prefab in waveSystem.enemyPrefabs)
        {
            Enemy e = prefab.GetComponent<Enemy>();
            if (e != null && e.enemyID == 20014) { minionPrefab = prefab; break; }
        }

        if (minionPrefab != null)
        {
            for (int i = 0; i < 2; i++)
            {
                // 보스 주변으로 소환 위치 스캔
                Vector3 spawnPos = transform.position + new Vector3(UnityEngine.Random.Range(-1.0f, 1.0f), 0f, UnityEngine.Random.Range(-1.0f, 1.0f));
                GameObject minion = Instantiate(minionPrefab, spawnPos, transform.rotation);

                minion.GetComponent<Enemy>().enemyID = 20014;
                minion.GetComponent<Enemy>().hasEvolved = true;

                // 소환된 미니언의 주행 엔진 락온
                MonsterMovement minionMove = minion.GetComponent<MonsterMovement>();
                NavMeshAgent minionAgent = minion.GetComponent<NavMeshAgent>();

                if (minionMove != null)
                {
                    // 보스가 주행 중이던 노선 인덱스(0 또는 1)를 복사합니다.
                    minionMove.pathIndex = movement.pathIndex;

                    // ★ [탈선/폭주 박멸]: 구식 웨이포인트 인덱스 동기화 코드를 삭제하고,
                    // 수선된 안전 스타트 루틴이 격발되도록 컴포넌트 스파크를 재부팅합니다.
                    minion.SetActive(false);
                    minion.SetActive(true);

                    // 파란색 선로 정중앙 바닥에 오차 없이 찰떡 도킹(Warp) 시켜서 가속도 폭주를 원천 봉쇄합니다.
                    if (minionAgent != null && minionAgent.isOnNavMesh)
                    {
                        minionAgent.Warp(spawnPos);
                    }
                }
            }
        }
    }
}