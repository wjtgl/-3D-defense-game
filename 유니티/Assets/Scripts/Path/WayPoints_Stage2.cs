using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 정의: Stage 2/3 전용 웨이포인트 관리 및 4개 노선 스폰 마스터 스크립트 (안전 보장형)
public class Waypoints_Stage2 : MonoBehaviour
{
    public static Waypoints_Stage2 Instance { get; private set; }

    [Header("경로 A (웨이브 1~6)")]
    public Transform leftWayPointA;
    public Transform rightWayPointsA;

    [Header("경로 B (웨이브 7~12)")]
    public Transform leftWayPointsB;
    public Transform rightWayPointsB;

    [Header("스폰 포인트 (경로별 시작 위치)")]
    public Transform[] spawnPoints;   // 0: LeftA, 1: RightA, 2: LeftB, 3: RightB (2개 할당 시 0~1 자동 순환)

    [Header("적 유닛 프리팹 카탈로그")]
    public GameObject[] enemyPrefabs;

    // 경로 배열 (MonsterMovement_Stage2에서 접근)
    public static Transform[] path1Points;
    public static Transform[] path2Points;
    public static Transform[] path3Points;
    public static Transform[] path4Points;

    void Awake()
    {
        // 씬 전환 시 이전 씬에서 넘어온 구버전 잔존 인스턴스 자동 파괴 처리
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SetupPaths();
    }

    public void ForceResetInstance()
    {
        Instance = this;
        SetupPaths();
    }

    void SetupPaths()
    {
        if (leftWayPointA != null)
            path1Points = ExtractChildren(leftWayPointA);

        if (rightWayPointsA != null)
            path2Points = ExtractChildren(rightWayPointsA);

        if (leftWayPointsB != null)
            path3Points = ExtractChildren(leftWayPointsB);

        if (rightWayPointsB != null)
            path4Points = ExtractChildren(rightWayPointsB);
    }

    Transform[] ExtractChildren(Transform parent)
    {
        Transform[] children = new Transform[parent.childCount];
        for (int i = 0; i < parent.childCount; i++)
            children[i] = parent.GetChild(i);
        return children;
    }

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogError("<color=red><b>[Waypoints_Stage2 에러]</b></color> 적 프리팹 카탈로그가 비어있습니다!");
            return;
        }

        // 엑셀의 Enemy_ID와 프리팹의 Enemy.enemyID 매칭 정밀 검사
        GameObject targetPrefab = System.Array.Find(enemyPrefabs, prefab =>
        {
            if (prefab == null) return false;
            Enemy enemyComp = prefab.GetComponent<Enemy>();
            return enemyComp != null && enemyComp.enemyID == enemyID;
        });

        // ID 매칭 실패 시 0번 기본 프리팹으로 안전 스폰
        if (targetPrefab == null)
        {
            Debug.LogWarning($"<color=orange><b>[Waypoints_Stage2 경고]</b></color> 엑셀 요구 ID ({enemyID})에 해당하는 적 프리팹이 카탈로그에 없어 0번 기본 프리팹으로 대체 스폰합니다.");
            targetPrefab = enemyPrefabs[0];
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("<color=red><b>[Waypoints_Stage2 에러]</b></color> spawnPoints 배열이 완전히 비어있습니다!");
            return;
        }

        // 스폰 포인트 개수(2개 또는 4개)에 맞춰 안전하게 범위를 보정
        int clampedPath = Mathf.Clamp(pathIdx, 0, spawnPoints.Length - 1);

        if (spawnPoints[clampedPath] == null)
        {
            clampedPath = 0;
        }

        Vector3 spawnPos = spawnPoints[clampedPath].position;

        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
        {
            spawnPos = new Vector3(hit.position.x, hit.position.y, hit.position.z);
        }

        GameObject enemyObj = Instantiate(targetPrefab, spawnPos, Quaternion.identity);

        MonsterMovement_Stage2 movementStage2 = enemyObj.GetComponent<MonsterMovement_Stage2>();
        if (movementStage2 != null)
        {
            movementStage2.pathIndex = pathIdx; // 실제 이동 노선 인덱스 전달
        }
        else
        {
            MonsterMovement movementStandard = enemyObj.GetComponent<MonsterMovement>();
            if (movementStandard != null)
            {
                movementStandard.pathIndex = clampedPath;
            }
        }
    }
}