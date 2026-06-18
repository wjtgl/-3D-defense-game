using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 정의 : 스폰 시점에 적을 강제로 터뜨리던 낡은 연산을 완전 도려내고, 순수하게 좌우 노선으로 유닛을 정상 출격시키는 안전 스폰 스크립트
public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }

    [Header("노선별 가이드라인 포인트 등록")]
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
        // 하이러키의 Left/Right WayPoints 내부 자식 노드들을 정직하게 배열로 추출합니다.
        GameObject p1Obj = GameObject.Find("Left WayPoints");
        if (p1Obj != null)
        {
            path1Points = new Transform[p1Obj.transform.childCount];
            for (int i = 0; i < p1Obj.transform.childCount; i++)
            {
                path1Points[i] = p1Obj.transform.GetChild(i);
            }
        }

        GameObject p2Obj = GameObject.Find("Right WayPoints");
        if (p2Obj != null)
        {
            path2Points = new Transform[p2Obj.transform.childCount];
            for (int i = 0; i < p2Obj.transform.childCount; i++)
            {
                path2Points[i] = p2Obj.transform.GetChild(i);
            }
        }
    }

    /// <summary>
    /// ★ [버그 완치 구역] 적 유닛 스폰 시점에 예전 자폭 명령을 내리던 뇌절 조건문을 완전히 도려내어 순수 소환 기능만 수행합니다.
    /// </summary>
    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

        // ID 매칭을 통해 올바른 적 프리팹 탐색
        GameObject targetPrefab = System.Array.Find(enemyPrefabs, prefab => prefab.GetComponent<Enemy>().enemyID == enemyID);

        if (targetPrefab == null) return;

        int clampedPath = Mathf.Clamp(pathIdx, 0, spawnPoints.Length - 1);
        Vector3 spawnPos = spawnPoints[clampedPath].position;

        // 안전하게 인스턴스 생성 출격
        GameObject enemyObj = Instantiate(targetPrefab, spawnPos, Quaternion.identity);

        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null)
        {
            movement.pathIndex = clampedPath;
        }
    }
}