using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }

    [Header("노선별 가이드라인 포인트 등록 (오브젝트 직접 연결 가능)")]
    public Transform leftWayPoints;
    public Transform rightWayPoints;
    public Transform[] spawnPoints;

    public static Transform[] path1Points;
    public static Transform[] path2Points;

    [Header("적 유닛 프리팹 카탈로그")]
    public GameObject[] enemyPrefabs;

    void Awake()
    {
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
        if (leftWayPoints == null)
        {
            GameObject p1Obj = GameObject.Find("Left WayPoints");
            if (p1Obj != null) leftWayPoints = p1Obj.transform;
        }

        if (rightWayPoints == null)
        {
            GameObject p2Obj = GameObject.Find("Right WayPoints");
            if (p2Obj != null) rightWayPoints = p2Obj.transform;
        }

        if (leftWayPoints != null)
        {
            path1Points = new Transform[leftWayPoints.childCount];
            for (int i = 0; i < leftWayPoints.childCount; i++)
            {
                path1Points[i] = leftWayPoints.GetChild(i);
            }
        }

        if (rightWayPoints != null)
        {
            path2Points = new Transform[rightWayPoints.childCount];
            for (int i = 0; i < rightWayPoints.childCount; i++)
            {
                path2Points[i] = rightWayPoints.GetChild(i);
            }
        }
    }

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogError($"<color=red><b>[Waypoints 에러]</b></color> {gameObject.scene.name} 씬의 Waypoints에 'Enemy Prefabs' 카탈로그가 비어있습니다! 적 프리팹을 등록해주세요.");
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
            Debug.LogError($"<color=red><b>[Waypoints 에러]</b></color> 엑셀이 요구하는 enemyID ({enemyID})를 가진 적 프리팹을 카탈로그에서 찾지 못했습니다! 프리팹의 enemyID 값을 확인하세요.");
            return;
        }

        int clampedPath = Mathf.Clamp(pathIdx, 0, 1);
        Transform[] targetPath = (clampedPath == 0) ? path1Points : path2Points;

        if (targetPath == null || targetPath.Length == 0)
        {
            Debug.LogError($"<color=red><b>[Waypoints 에러]</b></color> 경로 포인트(path1Points 또는 path2Points)가 세팅되지 않았습니다!");
            return;
        }

        // 기본값: 첫 번째 웨이포인트 위치
        Vector3 spawnPos = targetPath[0].position;
        string spawnSource = "첫 번째 웨이포인트 (targetPath[0])";

        // 스폰 포인트가 명시되어 있고 유효한 경우 사용
        if (spawnPoints != null && spawnPoints.Length > clampedPath && spawnPoints[clampedPath] != null)
        {
            // 실수로 웨이포인트 그룹(부모) 자체를 스폰 포인트로 넣었을 때의 예외 방어
            if (spawnPoints[clampedPath] == leftWayPoints || spawnPoints[clampedPath] == rightWayPoints)
            {
                Debug.LogWarning($"<color=orange><b>[Waypoints 경고]</b></color> SpawnPoints[{clampedPath}]에 웨이포인트 그룹이 지정되어 있습니다! 대신 첫 번째 웨이포인트 위치를 사용합니다.");
            }
            else
            {
                spawnPos = spawnPoints[clampedPath].position;
                spawnSource = $"지정된 스폰 오브젝트 [{spawnPoints[clampedPath].name}]";
            }
        }

        // NavMesh 샘플링으로 정확한 바닥 위치 보정
        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
        }
        else
        {
            Debug.LogWarning($"<color=orange><b>[Waypoints 경고]</b></color> NavMesh.SamplePosition 실패! 지정된 스폰 위치 근처에 NavMesh가 없습니다.");
        }

        Debug.Log($"<color=cyan><b>[Waypoints 스폰]</b></color> ID: {enemyID} | 노선: {clampedPath} | 출처: {spawnSource} | 최종 좌표: {spawnPos}");

        GameObject enemyObj = Instantiate(targetPrefab, spawnPos, Quaternion.identity);

        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null)
        {
            movement.pathIndex = clampedPath;
        }
    }
}