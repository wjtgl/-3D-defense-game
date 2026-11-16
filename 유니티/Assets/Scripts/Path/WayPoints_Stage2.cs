
using System;
using UnityEngine;
using UnityEngine.AI;

public class Waypoints_Stage2 : MonoBehaviour
{
    public static Waypoints_Stage2 Instance { get; private set; }

    [Header("스테이지 2 이동 경로")]
    public Transform wayPointA;
    public Transform wayPointB;

    [Header("몬스터 소환 위치 (0=A, 1=B)")]
    public Transform[] spawnPoints;

    [Header("몬스터 프리팹")]
    public GameObject[] enemyPrefabs;

    [Header("NavMesh 소환 설정")]
    [Min(0.05f)]
    public float navMeshSearchRadius = 1f;

    [Tooltip("SpawnPoint와 NavMesh 사이의 최대 수평 거리")]
    [Min(0.05f)]
    public float maxHorizontalDifference = 1f;

    [Tooltip("SpawnPoint와 NavMesh 사이의 최대 높이 차이")]
    [Min(0f)]
    public float spawnVerticalTolerance = 3f;

    [Tooltip("높이별 NavMesh 검사 간격")]
    [Min(0.1f)]
    public float heightProbeStep = 0.5f;

    [Header("디버그")]
    public bool showDebugLog = true;

    public static Transform[] path1Points;
    public static Transform[] path2Points;

    private int sampleFailCount;
    private int horizontalFailCount;
    private int verticalFailCount;

    private bool hasSample;
    private Vector3 nearestSample;
    private float nearestDistance;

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

    // ==========================================
    // 경로 등록
    // ==========================================

    private void SetupPaths()
    {
        path1Points = ExtractChildren(wayPointA);
        path2Points = ExtractChildren(wayPointB);

        if (showDebugLog)
        {
            Debug.Log(
                $"[Stage2 Spawn] 경로 등록 완료\n" +
                $"A 경로: {path1Points.Length}개\n" +
                $"B 경로: {path2Points.Length}개",
                this
            );
        }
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

    // ==========================================
    // 몬스터 소환
    // ==========================================

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null &&
            GameManager.instance.isGameOver)
            return;

        // 0=A, 1=B
        if (pathIdx != 0 && pathIdx != 1)
        {
            Debug.LogError(
                $"[Stage2 Spawn] 잘못된 경로: {pathIdx}",
                this
            );
            return;
        }

        Transform[] path = pathIdx == 0
            ? path1Points
            : path2Points;

        if (path == null ||
            path.Length < 2 ||
            path[0] == null ||
            path[1] == null)
        {
            Debug.LogError(
                $"[Stage2 Spawn] 경로 {(pathIdx == 0 ? "A" : "B")}의 " +
                "웨이포인트가 부족합니다.",
                this
            );
            return;
        }

        if (enemyPrefabs == null ||
            enemyPrefabs.Length == 0)
        {
            Debug.LogError(
                "[Stage2 Spawn] 몬스터 프리팹이 없습니다.",
                this
            );
            return;
        }

        // CSV Enemy ID에 해당하는 프리팹 찾기
        GameObject prefab = Array.Find(
            enemyPrefabs,
            p =>
            {
                if (p == null)
                    return false;

                Enemy enemy = p.GetComponent<Enemy>();

                return enemy != null &&
                       enemy.enemyID == enemyID;
            }
        );

        if (prefab == null)
        {
            Debug.LogError(
                $"[Stage2 Spawn] Enemy ID={enemyID} " +
                "프리팹을 찾지 못했습니다.",
                this
            );
            return;
        }

        // 이동 스크립트 검사
        MonsterMovement_Stage2 stage2Movement =
            prefab.GetComponent<MonsterMovement_Stage2>();

        MonsterMovement normalMovement =
            prefab.GetComponent<MonsterMovement>();

        if (stage2Movement == null ||
            normalMovement != null)
        {
            Debug.LogError(
                $"[Stage2 Spawn] {prefab.name} 이동 스크립트 오류!\n" +
                "MonsterMovement_Stage2만 부착해야 합니다.",
                prefab
            );
            return;
        }

        // NavMeshAgent 검사
        NavMeshAgent prefabAgent =
            prefab.GetComponent<NavMeshAgent>();

        if (prefabAgent == null)
        {
            Debug.LogError(
                $"[Stage2 Spawn] {prefab.name}: " +
                "NavMeshAgent가 없습니다.",
                prefab
            );
            return;
        }

        // ======================================
        // 소환 위치 선택
        // ======================================

        Vector3 requested = path[0].position;
        string source = "첫 번째 웨이포인트";

        if (spawnPoints != null &&
            spawnPoints.Length > pathIdx &&
            spawnPoints[pathIdx] != null)
        {
            Transform spawn = spawnPoints[pathIdx];

            if (spawn == wayPointA ||
                spawn == wayPointB)
            {
                Debug.LogWarning(
                    $"[Stage2 Spawn] SpawnPoints[{pathIdx}]가 " +
                    "경로 부모를 가리켜 첫 번째 자식을 사용합니다.",
                    this
                );
            }
            else
            {
                requested = spawn.position;
                source = spawn.name;
            }
        }

        // 몬스터의 Agent Type과 Area Mask 사용
        NavMeshQueryFilter filter =
            new NavMeshQueryFilter
            {
                agentTypeID = prefabAgent.agentTypeID,
                areaMask = prefabAgent.areaMask
            };

        // ======================================
        // NavMesh 위치 검색
        // ======================================

        if (!TryFindSpawnPosition(
            requested,
            filter,
            out Vector3 validSpawn))
        {
            string nearestInfo = hasSample
                ? $"가장 가까운 NavMesh: {nearestSample}\n" +
                  $"후보 거리: {nearestDistance:F2}"
                : "NavMesh 후보 자체를 찾지 못했습니다.";

            Debug.LogError(
                $"[Stage2 Spawn] NavMesh 소환 실패!\n" +
                $"몬스터: {prefab.name}\n" +
                $"경로: {(pathIdx == 0 ? "A" : "B")}\n" +
                $"SpawnPoint: {requested}\n" +
                $"검색 반경: {navMeshSearchRadius}\n" +
                $"수평 허용: {maxHorizontalDifference}\n" +
                $"높이 허용: {spawnVerticalTolerance}\n" +
                $"AgentType: {prefabAgent.agentTypeID}\n" +
                $"AreaMask: {prefabAgent.areaMask}\n" +
                $"-------------------------\n" +
                $"NavMesh 검색 실패: {sampleFailCount}\n" +
                $"수평 거리 초과: {horizontalFailCount}\n" +
                $"높이 차이 초과: {verticalFailCount}\n" +
                $"{nearestInfo}",
                this
            );
            return;
        }

        // ======================================
        // 몬스터 생성
        // ======================================

        GameObject enemyObj = Instantiate(
            prefab,
            validSpawn,
            Quaternion.identity
        );

        MonsterMovement_Stage2 movement =
            enemyObj.GetComponent<MonsterMovement_Stage2>();

        if (movement == null)
        {
            Debug.LogError(
                "[Stage2 Spawn] 생성된 몬스터에 " +
                "MonsterMovement_Stage2가 없습니다.",
                enemyObj
            );

            Destroy(enemyObj);
            return;
        }

        movement.pathIndex = pathIdx;

        if (showDebugLog)
        {
            Debug.Log(
                $"[Stage2 Spawn] 몬스터 소환 성공!\n" +
                $"몬스터: {enemyObj.name}\n" +
                $"Enemy ID: {enemyID}\n" +
                $"경로: {(pathIdx == 0 ? "A" : "B")}\n" +
                $"소환 기준: {source}\n" +
                $"원래 위치: {requested}\n" +
                $"NavMesh 위치: {validSpawn}\n" +
                $"높이 차이: " +
                $"{Mathf.Abs(requested.y - validSpawn.y):F2}",
                enemyObj
            );
        }
    }

    // ==========================================
    // 소환 위치 NavMesh 검색
    // ==========================================

    private bool TryFindSpawnPosition(
        Vector3 requested,
        NavMeshQueryFilter filter,
        out Vector3 result)
    {
        result = requested;

        sampleFailCount = 0;
        horizontalFailCount = 0;
        verticalFailCount = 0;

        hasSample = false;
        nearestSample = Vector3.zero;
        nearestDistance = float.PositiveInfinity;

        bool found = false;
        float bestScore = float.PositiveInfinity;

        // 원본 좌표 검사
        CheckCandidate(
            requested,
            requested,
            filter,
            ref found,
            ref bestScore,
            ref result
        );

        // 아래 / 위 높이 순차 검사
        float step = Mathf.Max(0.1f, heightProbeStep);
        float maxOffset = Mathf.Max(0f, spawnVerticalTolerance);

        int steps = Mathf.CeilToInt(maxOffset / step);

        for (int i = 1; i <= steps; i++)
        {
            float offset = Mathf.Min(
                i * step,
                maxOffset
            );

            CheckCandidate(
                requested + Vector3.down * offset,
                requested,
                filter,
                ref found,
                ref bestScore,
                ref result
            );

            CheckCandidate(
                requested + Vector3.up * offset,
                requested,
                filter,
                ref found,
                ref bestScore,
                ref result
            );
        }

        return found;
    }

    // ==========================================
    // NavMesh 후보 검사
    // ==========================================

    private void CheckCandidate(
        Vector3 probe,
        Vector3 requested,
        NavMeshQueryFilter filter,
        ref bool found,
        ref float bestScore,
        ref Vector3 result)
    {
        bool sampled = NavMesh.SamplePosition(
            probe,
            out NavMeshHit hit,
            navMeshSearchRadius,
            filter
        );

        if (!sampled)
        {
            sampleFailCount++;
            return;
        }

        float candidateDistance =
            Vector3.Distance(requested, hit.position);

        if (candidateDistance < nearestDistance)
        {
            nearestDistance = candidateDistance;
            nearestSample = hit.position;
            hasSample = true;
        }

        // 수평 X/Z 거리
        float horizontalDistance = Vector2.Distance(
            new Vector2(requested.x, requested.z),
            new Vector2(hit.position.x, hit.position.z)
        );

        // Y 높이 차이
        float verticalDistance =
            Mathf.Abs(requested.y - hit.position.y);

        if (horizontalDistance > maxHorizontalDifference)
        {
            horizontalFailCount++;
            return;
        }

        if (verticalDistance > spawnVerticalTolerance)
        {
            verticalFailCount++;
            return;
        }

        // 수평 거리 우선, 높이 차이 보조
        float score =
            horizontalDistance + verticalDistance * 0.1f;

        if (score >= bestScore)
            return;

        bestScore = score;
        result = hit.position;
        found = true;
    }

    // ==========================================
    // Scene Gizmos
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
            return;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null)
                continue;

            Vector3 position = spawnPoints[i].position;

            Gizmos.color = i == 0
                ? Color.green
                : Color.cyan;

            Gizmos.DrawWireSphere(position, 0.5f);

            Gizmos.DrawLine(
                position,
                position + Vector3.down * spawnVerticalTolerance
            );

            Gizmos.DrawLine(
                position,
                position + Vector3.up * spawnVerticalTolerance
            );
        }
    }
}
