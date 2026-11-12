using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Waypoints_Stage2 : MonoBehaviour
{
    public static Waypoints_Stage2 Instance { get; private set; }

    [Header("경로 설정 (총 2개 노선)")]
    public Transform wayPointA; // 첫 번째 경로 부모
    public Transform wayPointB; // 두 번째 경로 부모

    [Header("스폰 포인트 (경로별 시작 위치 - 2개)")]
    public Transform[] spawnPoints; // 0: 경로 A 시작점, 1: 경로 B 시작점

    [Header("적 유닛 프리팹 카탈로그")]
    public GameObject[] enemyPrefabs;

    // 2개 경로 배열 (MonsterMovement_Stage2에서 접근)
    public static Transform[] path1Points;
    public static Transform[] path2Points;

    void Awake()
    {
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
        if (wayPointA != null)
            path1Points = ExtractChildren(wayPointA);

        if (wayPointB != null)
            path2Points = ExtractChildren(wayPointB);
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

        if (targetPrefab == null)
        {
            Debug.LogWarning($"<color=orange><b>[Waypoints_Stage2 경고]</b></color> 엑셀 요구 ID ({enemyID})에 해당하는 적 프리팹이 없어 0번 기본 프리팹으로 대체 스폰합니다.");
            targetPrefab = enemyPrefabs[0];
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("<color=red><b>[Waypoints_Stage2 에러]</b></color> spawnPoints 배열이 비어있습니다!");
            return;
        }

        // 2개 경로(0번, 1번) 범위 내로 안전하게 클램프 보정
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
            movementStage2.pathIndex = clampedPath; // 0 또는 1 전달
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