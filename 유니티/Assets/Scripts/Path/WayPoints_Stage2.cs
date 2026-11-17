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

    [Header("소환 위치 NavMesh 검사")]
    [Min(0.05f)] public float navMeshSearchRadius = 1f;
    [Min(0f)] public float maxHeightDifference = 3f;
    [Min(0.05f)] public float maxHorizontalDifference = 1f;
    [Min(0.1f)] public float heightProbeStep = 0.5f;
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
        if (Instance != this) return;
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
        path1Points = ExtractChildren(wayPointA);
        path2Points = ExtractChildren(wayPointB);
        if (showDebugLog)
            Debug.Log($"[Stage2 Spawn] 경로 등록: A={path1Points.Length}개, B={path2Points.Length}개", this);
    }

    private Transform[] ExtractChildren(Transform parent)
    {
        if (parent == null) return new Transform[0];
        Transform[] points = new Transform[parent.childCount];
        for (int i = 0; i < points.Length; i++)
            points[i] = parent.GetChild(i);
        return points;
    }

    public void SpawnEnemy(int enemyID, int pathIdx)
    {
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

        if (pathIdx != 0 && pathIdx != 1)
        {
            Debug.LogError($"[Stage2 Spawn] 잘못된 pathIndex={pathIdx} (0=A, 1=B)", this);
            return;
        }

        Transform[] path = pathIdx == 0 ? path1Points : path2Points;
        if (path == null || path.Length < 2 || path[0] == null)
        {
            Debug.LogError($"[Stage2 Spawn] {(pathIdx == 0 ? "A" : "B")} 경로 포인트가 부족합니다.", this);
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogError("[Stage2 Spawn] Enemy Prefabs 배열이 비었습니다.", this);
            return;
        }

        GameObject prefab = Array.Find(enemyPrefabs, p =>
        {
            if (p == null) return false;
            Enemy e = p.GetComponent<Enemy>();
            return e != null && e.enemyID == enemyID;
        });

        if (prefab == null)
        {
            Debug.LogError($"[Stage2 Spawn] Enemy ID={enemyID} 프리팹이 없습니다.", this);
            return;
        }

        MonsterMovement_Stage2 stage2Movement = prefab.GetComponent<MonsterMovement_Stage2>();
        MonsterMovement standardMovement = prefab.GetComponent<MonsterMovement>();
        // 스테이지 2 중간보스 MALLOX(ID 20051)만 일반 MonsterMovement 예외.
        // MidBossMallox의 RequireComponent(typeof(MonsterMovement))와 충돌 방지.
        bool isMallox = enemyID == 20051;
        bool validMovement = isMallox
            ? (standardMovement != null && stage2Movement == null)
            : (stage2Movement != null && standardMovement == null);
        if (!validMovement)
        {
            Debug.LogError($"[Stage2 Spawn] {prefab.name}: 이동 스크립트 설정 오류. " +
                           $"MALLOX={isMallox}, Stage2={stage2Movement != null}, Normal={standardMovement != null}. " +
                           (isMallox ? "MALLOX에는 MonsterMovement만 필요합니다." : "일반 몬스터에는 MonsterMovement_Stage2만 필요합니다."), prefab);
            return;
        }

        NavMeshAgent prefabAgent = prefab.GetComponent<NavMeshAgent>();
        if (prefabAgent == null)
        {
            Debug.LogError($"[Stage2 Spawn] {prefab.name}: NavMeshAgent가 없습니다.", prefab);
            return;
        }

        Vector3 requested = path[0].position;
        string source = "첫 번째 웨이포인트";
        if (spawnPoints != null && spawnPoints.Length > pathIdx && spawnPoints[pathIdx] != null)
        {
            Transform spawn = spawnPoints[pathIdx];
            if (spawn == wayPointA || spawn == wayPointB)
                Debug.LogWarning($"[Stage2 Spawn] SpawnPoints[{pathIdx}]가 경로 부모입니다. 첫 번째 포인트 사용.", this);
            else
            {
                requested = spawn.position;
                source = spawn.name;
            }
        }

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = prefabAgent.agentTypeID,
            areaMask = prefabAgent.areaMask
        };

        if (!TryFindSpawnPosition(requested, filter, out Vector3 navPosition, out string reason))
        {
            Debug.LogError($"[Stage2 Spawn] 스폰 위치 NavMesh 검사 실패: {prefab.name}\n" +
                           $"경로={pathIdx}, 원본={requested}, AgentType={prefabAgent.agentTypeID}\n" +
                           $"검색반경={navMeshSearchRadius}, 높이허용={maxHeightDifference}, " +
                           $"수평허용={maxHorizontalDifference}\n상세원인={reason}", this);
            return;
        }

        GameObject enemyObj = Instantiate(prefab, navPosition, Quaternion.identity);
        // Instantiate 이후 첫 Start/InitializeMovement 전에 pathIndex를 넘긴다.
        if (isMallox)
        {
            MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
            if (movement == null)
            {
                Debug.LogError("[Stage2 Spawn] MALLOX 일반 이동 스크립트 없음", enemyObj);
                Destroy(enemyObj);
                return;
            }
            movement.pathIndex = pathIdx;
        }
        else
        {
            MonsterMovement_Stage2 movement = enemyObj.GetComponent<MonsterMovement_Stage2>();
            if (movement == null)
            {
                Debug.LogError("[Stage2 Spawn] 생성된 몬스터의 이동 스크립트가 없습니다.", enemyObj);
                Destroy(enemyObj);
                return;
            }
            movement.pathIndex = pathIdx;
            // 소환과 이동의 탐색 허용치가 달라 목적지를 못 찾는 문제 방지
            movement.ConfigureWaypointSearch(
                maxHorizontalDifference, maxHeightDifference, heightProbeStep);
        }

        if (showDebugLog)
            Debug.Log($"[Stage2 Spawn] 소환 성공: {enemyObj.name}, ID={enemyID}, " +
                      $"경로={(pathIdx == 0 ? "A" : "B")}, Source={source}, " +
                      $"요청={requested}, NavMesh={navPosition}, " +
                      $"높이차={Mathf.Abs(requested.y - navPosition.y):F2}", enemyObj);
    }

    private bool TryFindSpawnPosition(Vector3 requested, NavMeshQueryFilter filter,
                                      out Vector3 destination, out string reason)
    {
        destination = requested;
        reason = "해당 Agent Type/Area Mask에서 NavMesh를 찾지 못했습니다.";

        float step = Mathf.Max(0.1f, heightProbeStep);
        int count = Mathf.CeilToInt(maxHeightDifference / step);
        bool sampledAny = false;
        float nearestHorizontal = float.MaxValue;
        float nearestVertical = float.MaxValue;
        float bestScore = float.MaxValue;
        bool foundValid = false;

        // 소환 지점 높이뿐 아니라 위아래를 탐색한다.
        // 다른 길이나 다른 층의 NavMesh로 이동하지 않도록 수평/수직 거리 모두 제한한다.
        for (int i = -count; i <= count; i++)
        {
            Vector3 probe = requested + Vector3.up * (i * step);
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, navMeshSearchRadius, filter))
                continue;

            sampledAny = true;
            float horizontal = Vector2.Distance(
                new Vector2(requested.x, requested.z),
                new Vector2(hit.position.x, hit.position.z));
            float vertical = Mathf.Abs(requested.y - hit.position.y);
            nearestHorizontal = Mathf.Min(nearestHorizontal, horizontal);
            nearestVertical = Mathf.Min(nearestVertical, vertical);

            if (horizontal > maxHorizontalDifference || vertical > maxHeightDifference)
                continue;

            float score = horizontal + vertical * 0.1f;
            if (score < bestScore)
            {
                bestScore = score;
                destination = hit.position;
                foundValid = true;
            }
        }

        if (foundValid)
        {
            reason = "성공";
            return true;
        }

        if (sampledAny)
            reason = $"NavMesh는 감지했으나 허용 범위 밖입니다. " +
                     $"탐색 중 최소 수평차={nearestHorizontal:F2}, 최소 높이차={nearestVertical:F2}. " +
                     "두 최솟값이 동일한 NavMesh 후보에서 나온 값은 아닐 수 있습니다.";
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null) return;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null) continue;
            Gizmos.color = i == 0 ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(spawnPoints[i].position, 0.5f);
        }
    }
}
