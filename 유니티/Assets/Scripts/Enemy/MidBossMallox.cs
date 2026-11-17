using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// 스테이지 2 중간보스 MALLOX (20051): 일반 MonsterMovement 사용 예외
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(MonsterMovement))]
public class MidBossMallox : MonoBehaviour
{
    private Enemy enemyStats;
    private MonsterMovement movement;
    private bool phase2Triggered = false;

    private void Awake()
    {
        enemyStats = GetComponent<Enemy>();
        movement = GetComponent<MonsterMovement>();
        if (enemyStats != null) enemyStats.enemyID = 20051;
    }

    private void Start()
    {
        Debug.LogWarning("<color=orange><b>[MID-BOSS APPEAR]</b></color> 중간 보스 MALLOX가 전장에 출현했습니다!");
        StartCoroutine(MalloxSkillLoop());
    }

    private void Update()
    {
        if (enemyStats == null || enemyStats.health <= 0f) return;
        float hpPercent = enemyStats.maxHealth > 0f ? enemyStats.health / enemyStats.maxHealth * 100f : 0f;
        if (hpPercent <= 50f && !phase2Triggered) TriggerPhase2();
    }

    private void TriggerPhase2()
    {
        phase2Triggered = true;
        enemyStats.moveSpeed *= 1.8f;
        enemyStats.currentSpeed = enemyStats.moveSpeed;
        Debug.LogWarning("<color=orange><b>[MALLOX PHASE 2]</b></color> 체력 50% 돌입! 속도 1.8배");
    }

    private IEnumerator MalloxSkillLoop()
    {
        yield return new WaitForSeconds(3f);
        while (enemyStats != null && enemyStats.health > 0f && !enemyStats.IsDeadCheck())
        {
            float healAmount = enemyStats.maxHealth * 0.02f;
            enemyStats.health = Mathf.Min(enemyStats.maxHealth, enemyStats.health + healAmount);
            Debug.Log($"<color=green>[MALLOX 재생]</color> +{healAmount} HP 회복");
            CastWideStun(3f);
            SpawnMinions();
            yield return new WaitForSeconds(15f);
        }
    }

    private void CastWideStun(float duration)
    {
        Turret[] allTurrets = FindObjectsByType<Turret>(FindObjectsSortMode.None);
        foreach (Turret turret in allTurrets)
            if (turret != null && Vector3.Distance(transform.position, turret.transform.position) <= 8f)
                turret.ApplyTowerStun(duration);
    }

    private void SpawnMinions()
    {
        if (movement == null) return;

        // Stage2 씬에는 Waypoints가 아니라 Waypoints_Stage2만 있을 수 있다.
        Waypoints_Stage2 stage2 = Waypoints_Stage2.Instance;
        Waypoints normal = Waypoints.Instance;
        GameObject[] prefabs = stage2 != null ? stage2.enemyPrefabs : (normal != null ? normal.enemyPrefabs : null);
        if (prefabs == null) return;

        GameObject minionPrefab = Array.Find(prefabs, p =>
        {
            if (p == null) return false;
            Enemy e = p.GetComponent<Enemy>();
            return e != null && e.enemyID == 20014;
        });
        if (minionPrefab == null)
        {
            Debug.LogWarning("[MALLOX] 미니언 프리팹(Enemy ID=20014)이 소환 목록에 없음", this);
            return;
        }

        NavMeshAgent prefabAgent = minionPrefab.GetComponent<NavMeshAgent>();
        if (prefabAgent == null) return;
        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = prefabAgent.agentTypeID,
            areaMask = prefabAgent.areaMask
        };

        for (int i = 0; i < 2; i++)
        {
            Vector3 around = transform.position + new Vector3(
                UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
            if (!NavMesh.SamplePosition(around, out NavMeshHit hit, 2f, filter))
            {
                Debug.LogWarning("[MALLOX] 미니언 스폰 위치 NavMesh 탐색 실패", this);
                continue;
            }

            GameObject minion = Instantiate(minionPrefab, hit.position, transform.rotation);
            Enemy minionEnemy = minion.GetComponent<Enemy>();
            if (minionEnemy != null)
            {
                minionEnemy.enemyID = 20014;
                minionEnemy.hasEvolved = true;
            }
            if (stage2 != null)
            {
                MonsterMovement_Stage2 mm = minion.GetComponent<MonsterMovement_Stage2>();
                if (mm == null)
                {
                    Debug.LogError("[MALLOX] 스테이지2 미니언에는 MonsterMovement_Stage2가 필요합니다", minion);
                    Destroy(minion);
                    continue;
                }
                mm.pathIndex = movement.pathIndex;
            }
            else
            {
                MonsterMovement mm = minion.GetComponent<MonsterMovement>();
                if (mm == null)
                {
                    Debug.LogError("[MALLOX] 일반 미니언에는 MonsterMovement가 필요합니다", minion);
                    Destroy(minion);
                    continue;
                }
                mm.pathIndex = movement.pathIndex;
            }
        }
    }
}
