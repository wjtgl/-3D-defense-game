
using UnityEngine;
using UnityEngine.AI;

public class Waypoints_Stage2 : MonoBehaviour
{
    public static Waypoints_Stage2 Instance
    {
        get;
        private set;
    }

    [Header("스테이지 2 이동 경로")]
    public Transform wayPointA;
    public Transform wayPointB;

    [Header("몬스터 소환 위치")]
    public Transform[] spawnPoints;

    [Header("몬스터 프리팹")]
    public GameObject[] enemyPrefabs;

    [Header("NavMesh 설정")]
    public float navMeshSearchRadius = 5f;

    public static Transform[] path1Points;
    public static Transform[] path2Points;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SetupPaths();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            path1Points = null;
            path2Points = null;
        }
    }

    public void ForceResetInstance()
    {
        Instance = this;
        SetupPaths();
    }

    private void SetupPaths()
    {
        path1Points = ExtractChildren(wayPointA);
        path2Points = ExtractChildren(wayPointB);

        Debug.Log(
            $"[Stage2] 경로 등록 완료 / " +
            $"A: {path1Points.Length}개 / " +
            $"B: {path2Points.Length}개"
        );
    }

    private Transform[] ExtractChildren(Transform parent)
    {
        if (parent == null)
            return new Transform[0];

        Transform[] points =
            new Transform[parent.childCount];

        for (int i = 0; i < parent.childCount; i++)
        {
            points[i] = parent.GetChild(i);
        }

        return points;
    }

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null &&
            GameManager.instance.isGameOver)
            return;

        if (enemyPrefabs == null ||
            enemyPrefabs.Length == 0)
        {
            Debug.LogError(
                "[Stage2] 몬스터 프리팹이 없습니다."
            );
            return;
        }

        int selectedPath = Mathf.Clamp(pathIdx, 0, 1);

        Transform[] path = selectedPath == 0
            ? path1Points
            : path2Points;

        if (path == null ||
            path.Length < 2 ||
            path[0] == null)
        {
            Debug.LogError(
                $"[Stage2] 경로 {selectedPath}가 " +
                "정상적으로 설정되지 않았습니다."
            );
            return;
        }

        GameObject targetPrefab =
            System.Array.Find(enemyPrefabs, prefab =>
            {
                if (prefab == null)
                    return false;

                Enemy enemy = prefab.GetComponent<Enemy>();

                return enemy != null &&
                       enemy.enemyID == enemyID;
            });

        if (targetPrefab == null)
        {
            Debug.LogWarning(
                $"[Stage2] Enemy ID {enemyID}를 " +
                "찾지 못했습니다. 기본 프리팹 사용."
            );

            targetPrefab = enemyPrefabs[0];
        }

        if (targetPrefab == null)
        {
            Debug.LogError("[Stage2] 기본 프리팹도 없습니다.");
            return;
        }

        Vector3 spawnPos = path[0].position;

        if (spawnPoints != null &&
            spawnPoints.Length > selectedPath &&
            spawnPoints[selectedPath] != null)
        {
            spawnPos = spawnPoints[selectedPath].position;
        }

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(
            spawnPos,
            out hit,
            navMeshSearchRadius,
            NavMesh.AllAreas))
        {
            Debug.LogError(
                $"[Stage2] NavMesh 탐색 실패!\n" +
                $"경로: {selectedPath}\n" +
                $"위치: {spawnPos}\n" +
                "NavMeshSurface Bake와 SpawnPoint를 확인하세요."
            );
            return;
        }

        spawnPos = hit.position;

        GameObject enemyObj = Instantiate(
            targetPrefab,
            spawnPos,
            Quaternion.identity
        );

        MonsterMovement_Stage2 movement =
            enemyObj.GetComponent<MonsterMovement_Stage2>();

        MonsterMovement standard =
            enemyObj.GetComponent<MonsterMovement>();

        if (movement != null && standard != null)
        {
            Debug.LogError(
                "[Stage2] 몬스터에 이동 스크립트가 " +
                "두 개 붙어 있습니다. 하나만 사용하세요.",
                enemyObj
            );

            Destroy(enemyObj);
            return;
        }

        if (movement != null)
        {
            movement.pathIndex = selectedPath;
        }
        else if (standard != null)
        {
            standard.pathIndex = selectedPath;
        }
        else
        {
            Debug.LogError(
                "[Stage2] 몬스터 이동 스크립트가 없습니다.",
                enemyObj
            );

            Destroy(enemyObj);
            return;
        }

        Debug.Log(
            $"[Stage2] 몬스터 소환 완료 / " +
            $"ID: {enemyID} / " +
            $"경로: {selectedPath} / " +
            $"위치: {spawnPos}"
        );
    }
}
