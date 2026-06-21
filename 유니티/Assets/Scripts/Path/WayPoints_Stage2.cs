using UnityEngine;

// 정의: Stage 2 전용 웨이포인트 관리 스크립트
// 4개의 경로(LeftA, RightA, LeftB, RightB)를 관리합니다.
public class Waypoints_Stage2 : MonoBehaviour
{
    public static Waypoints_Stage2 Instance { get; private set; }

    [Header("경로 A (웨이브 1~6)")]
    public Transform leftWayPointA;   // Left WayPointA 오브젝트 연결
    public Transform rightWayPointsA; // Right WayPointsA 오브젝트 연결

    [Header("경로 B (웨이브 7~12)")]
    public Transform leftWayPointsB;  // Left WayPointsB 오브젝트 연결
    public Transform rightWayPointsB; // Right WayPointsB 오브젝트 연결

    [Header("스폰 포인트 (경로별 시작 위치)")]
    public Transform[] spawnPoints;   // 0: LeftA, 1: RightA, 2: LeftB, 3: RightB

    [Header("적 유닛 프리팹 카탈로그")]
    public GameObject[] enemyPrefabs;

    // 경로 배열 (static으로 MonsterMovement_Stage2에서 접근)
    public static Transform[] path1Points; // LeftA
    public static Transform[] path2Points; // RightA
    public static Transform[] path3Points; // LeftB
    public static Transform[] path4Points; // RightB

    void Awake()
    {
        Instance = this;
        SetupPaths();
    }

    void SetupPaths()
    {
        // 각 경로 오브젝트의 자식들을 배열로 추출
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

        GameObject targetPrefab = System.Array.Find(enemyPrefabs,
            prefab => prefab.GetComponent<Enemy>().enemyID == enemyID);
        if (targetPrefab == null) return;

        int clampedPath = Mathf.Clamp(pathIdx, 0, spawnPoints.Length - 1);
        Vector3 spawnPos = spawnPoints[clampedPath].position;

        GameObject enemyObj = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
        MonsterMovement_Stage2 movement = enemyObj.GetComponent<MonsterMovement_Stage2>();
        if (movement != null)
            movement.pathIndex = clampedPath;
    }
}