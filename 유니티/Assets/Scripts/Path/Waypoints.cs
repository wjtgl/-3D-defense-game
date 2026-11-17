
using System;
using UnityEngine;
using UnityEngine.AI;

public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }

    [Header("경로 설정")]
    public Transform leftWayPoints;
    public Transform rightWayPoints;

    [Header("몬스터 소환 위치 (0=A, 1=B)")]
    public Transform[] spawnPoints;

    [Header("몬스터 프리팹")]
    public GameObject[] enemyPrefabs;

    [Header("NavMesh 탐색 설정")]
    [Min(0.05f)]
    public float navMeshSearchRadius = 0.5f;

    [Min(0f)]
    public float maxHeightDifference = 0.5f;

    [Tooltip("소환점과 NavMesh 표면 사이 최대 수평 거리")]
    [Min(0.05f)] public float maxHorizontalDifference = 1f;
    [Tooltip("SpawnPoint 위아래로 검색할 간격")]
    [Min(0.1f)] public float heightProbeStep = 0.5f;

    [Header("디버그")]
    public bool showDebugLog = true;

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
        if (Instance != this)
            return;

        Instance = null;
        path1Points = null;
        path2Points = null;
    }

    public void ForceResetInstance()
    {
        Instance = this;
        SetupPaths();
    }

    private void SetupPaths()
    {
        // Inspector 연결이 우선. 자동 검색은 해당 씬 내부에서만 수행한다.
        if (leftWayPoints == null)
            leftWayPoints = FindSceneTransform("Left WayPoints");
        if (rightWayPoints == null)
            rightWayPoints = FindSceneTransform("Right WayPoints");

        path1Points = GetChildPoints(leftWayPoints);
        path2Points = GetChildPoints(rightWayPoints);

        if (leftWayPoints == null || rightWayPoints == null ||
            path1Points.Length < 2 || path2Points.Length < 2)
        {
            Debug.LogError(
                $"[Waypoints] A/B 경로 연결 실패! Scene={gameObject.scene.name}\n" +
                $"A 부모={(leftWayPoints != null ? leftWayPoints.name : "없음")}, 포인트={path1Points.Length}\n" +
                $"B 부모={(rightWayPoints != null ? rightWayPoints.name : "없음")}, 포인트={path2Points.Length}\n" +
                "Inspector의 Left Way Points / Right Way Points에 경로 부모를 연결하고, " +
                "각 부모 아래 이동 순서대로 자식 포인트를 2개 이상 넣으세요.", this);
        }
        else if (showDebugLog)
        {
            Debug.Log($"[Waypoints] A/B 경로 연결 성공: {gameObject.scene.name} " +
                $"A={leftWayPoints.name}({path1Points.Length}), " +
                $"B={rightWayPoints.name}({path2Points.Length})", this);
        }
    }

    // 다른 씬에 존재하는 동명 오브젝트를 잘못 찾지 않도록 현재 씬에서만 검색.
    private Transform FindSceneTransform(string objectName)
    {
        if (!gameObject.scene.IsValid()) return null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            Transform found = FindChildRecursive(root.transform, objectName);
            if (found != null) return found;
        }
        return null;
    }

    private Transform FindChildRecursive(Transform parent, string objectName)
    {
        if (parent.name == objectName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), objectName);
            if (found != null) return found;
        }
        return null;
    }

    // MonsterMovement가 자신의 씬에 속한 Waypoints에서 A/B 경로를 직접 가져온다.
    public Transform[] GetPath(int pathIdx)
    {
        if (path1Points == null || path2Points == null ||
            path1Points.Length < 2 || path2Points.Length < 2)
            SetupPaths();

        if (pathIdx == 0) return GetChildPoints(leftWayPoints);
        if (pathIdx == 1) return GetChildPoints(rightWayPoints);
        return Array.Empty<Transform>();
    }

    private Transform[] GetChildPoints(Transform parent)
    {
        if (parent == null)
            return new Transform[0];

        Transform[] result =
            new Transform[parent.childCount];

        for (int i = 0; i < parent.childCount; i++)
        {
            result[i] = parent.GetChild(i);
        }

        return result;
    }

    // ================================================
    // 몬스터 생성
    // ================================================

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null &&
            GameManager.instance.isGameOver)
            return;

        if (pathIdx != 0 && pathIdx != 1)
        {
            Debug.LogError(
                $"[Waypoints] 경로 번호 오류: {pathIdx}\n" +
                "0=A, 1=B만 허용합니다.",
                this
            );
            return;
        }

        Transform[] targetPath = GetPath(pathIdx);

        if (targetPath == null ||
            targetPath.Length < 2 ||
            targetPath[0] == null)
        {
            Debug.LogError(
                $"[Waypoints] {pathIdx}번 경로가 " +
                "설정되지 않았습니다.",
                this
            );
            return;
        }

        GameObject prefab = FindEnemyPrefab(enemyID);

        if (prefab == null)
        {
            Debug.LogError(
                $"[Waypoints] Enemy ID {enemyID}의 " +
                "프리팹을 찾지 못했습니다.",
                this
            );
            return;
        }

        // 몬스터 생성 전에 이동 스크립트 확인
        MonsterMovement movement =
            prefab.GetComponent<MonsterMovement>();

        MonsterMovement_Stage2 stage2Movement =
            prefab.GetComponent<MonsterMovement_Stage2>();

        if (movement != null &&
            stage2Movement != null)
        {
            Debug.LogError(
                $"[Waypoints] 프리팹 이동 스크립트 중복!\n" +
                $"Prefab: {prefab.name}\n" +
                "MonsterMovement와 " +
                "MonsterMovement_Stage2 중 " +
                "하나만 남겨주세요.",
                prefab
            );
            return;
        }

        if (movement == null)
        {
            Debug.LogError(
                $"[Waypoints] 일반 이동 스크립트 없음\n" +
                $"Prefab: {prefab.name}\n" +
                "Stage 1/3 프리팹에는 " +
                "MonsterMovement가 필요합니다.",
                prefab
            );
            return;
        }

        NavMeshAgent prefabAgent =
            prefab.GetComponent<NavMeshAgent>();

        if (prefabAgent == null)
        {
            Debug.LogError(
                $"[Waypoints] NavMeshAgent 없음: " +
                prefab.name,
                prefab
            );
            return;
        }

        // SpawnPoint 좌표 가져오기
        if (!TryGetSpawnPosition(
            pathIdx,
            targetPath,
            out Vector3 requestedPosition))
        {
            return;
        }

        // 현재 몬스터와 같은 Agent Type 사용
        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = prefabAgent.agentTypeID,
                areaMask = prefabAgent.areaMask
            };

        if (!TryFindSpawnNavMesh(requestedPosition, filter, out Vector3 finalPosition,
                                 out string reason))
        {
            Debug.LogError(
                $"[Waypoints] 스폰 위치 NavMesh 탐색 실패! Enemy={enemyID} " +
                $"경로={(pathIdx == 0 ? "A" : "B")}\n" +
                $"Spawn={requestedPosition}, AgentType={prefabAgent.agentTypeID}\n" +
                $"반경={navMeshSearchRadius}, 수평허용={maxHorizontalDifference}, " +
                $"높이허용={maxHeightDifference}\n원인={reason}", this);
            return;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[Waypoints] 소환 위치 검사 성공\n" +
                $"Enemy ID: {enemyID}\n" +
                $"Path: {(pathIdx == 0 ? "A" : "B")}\n" +
                $"요청 위치: {requestedPosition}\n" +
                $"NavMesh 위치: {finalPosition}",
                this
            );
        }

        // 소환
        GameObject enemyObject = Instantiate(
            prefab,
            finalPosition,
            Quaternion.identity
        );

        // pathIndex 적용
        MonsterMovement spawnedMovement =
            enemyObject.GetComponent<MonsterMovement>();

        if (spawnedMovement == null)
        {
            Debug.LogError(
                $"[Waypoints] 생성된 몬스터에 " +
                $"MonsterMovement 없음: {enemyObject.name}",
                enemyObject
            );

            Destroy(enemyObject);
            return;
        }

        spawnedMovement.pathIndex = pathIdx;

        if (showDebugLog)
        {
            Debug.Log(
                $"[Waypoints] 몬스터 소환 완료\n" +
                $"Name: {enemyObject.name}\n" +
                $"Enemy ID: {enemyID}\n" +
                $"Path: {(pathIdx == 0 ? "A" : "B")}\n" +
                $"실제 좌표: {enemyObject.transform.position}",
                enemyObject
            );
        }
    }

    private bool TryFindSpawnNavMesh(Vector3 requested, NavMeshQueryFilter filter,
        out Vector3 result, out string reason)
    {
        result = requested;
        reason = "NavMesh 미발견 또는 허용 범위 밖";
        float bestScore = float.PositiveInfinity;
        float step = Mathf.Max(0.1f, heightProbeStep);
        int steps = Mathf.CeilToInt(maxHeightDifference / step);
        bool sampled = false;
        for (int i = -steps; i <= steps; i++)
        {
            Vector3 probe = requested + Vector3.up * (i * step);
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit,
                Mathf.Max(0.05f, navMeshSearchRadius), filter)) continue;
            sampled = true;
            float flat = Vector2.Distance(new Vector2(requested.x, requested.z),
                                          new Vector2(hit.position.x, hit.position.z));
            float height = Mathf.Abs(requested.y - hit.position.y);
            if (flat > maxHorizontalDifference || height > maxHeightDifference) continue;
            float score = flat * 4f + height;
            if (score >= bestScore) continue;
            result = hit.position;
            bestScore = score;
        }
        if (bestScore < float.PositiveInfinity) return true;
        reason = sampled ? "NavMesh가 있지만 수평/높이 허용치 초과" :
            "근처에 해당 Agent Type/Area Mask의 NavMesh가 없음 (Bake 확인)";
        return false;
    }

    // ================================================
    // 몬스터 프리팹 검색
    // ================================================

    private GameObject FindEnemyPrefab(int enemyID)
    {
        if (enemyPrefabs == null ||
            enemyPrefabs.Length == 0)
        {
            Debug.LogError(
                "[Waypoints] Enemy Prefabs가 비어 있습니다.",
                this
            );
            return null;
        }

        return Array.Find(
            enemyPrefabs,
            prefab =>
            {
                if (prefab == null)
                    return false;

                Enemy enemy =
                    prefab.GetComponent<Enemy>();

                return enemy != null &&
                       enemy.enemyID == enemyID;
            }
        );
    }

    // ================================================
    // 소환 위치 가져오기
    // ================================================

    private bool TryGetSpawnPosition(
        int pathIdx,
        Transform[] targetPath,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        if (spawnPoints != null &&
            spawnPoints.Length > pathIdx &&
            spawnPoints[pathIdx] != null)
        {
            Transform spawn = spawnPoints[pathIdx];

            // 경로 그룹 자체를 등록한 경우
            if (spawn == leftWayPoints ||
                spawn == rightWayPoints)
            {
                Debug.LogError(
                    $"[Waypoints] SpawnPoints[{pathIdx}]에 " +
                    "경로 그룹 자체가 연결되어 있습니다.\n" +
                    "실제 SpawnPoint 오브젝트를 연결하세요.",
                    this
                );
                return false;
            }

            spawnPosition = spawn.position;
            return true;
        }

        Debug.LogWarning(
            $"[Waypoints] SpawnPoints[{pathIdx}]가 " +
            "없어 첫 번째 웨이포인트를 사용합니다.",
            this
        );

        if (targetPath == null ||
            targetPath.Length == 0 ||
            targetPath[0] == null)
            return false;

        spawnPosition = targetPath[0].position;
        return true;
    }

    // ================================================
    // Scene 디버그 표시
    // ================================================

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
            return;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null)
                continue;

            Vector3 pos = spawnPoints[i].position;

            Gizmos.color =
                i == 0 ? Color.green : Color.cyan;

            Gizmos.DrawWireSphere(pos, 0.5f);

            Gizmos.DrawLine(
                pos,
                pos + Vector3.up * 2f
            );
        }
    }
}
