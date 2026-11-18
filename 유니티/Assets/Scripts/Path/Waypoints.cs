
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

    [Header("소환 실패 시 대체 위치")]
    [Tooltip("지정된 SpawnPoint에서 NavMesh를 찾지 못하면 같은 경로의 첫 번째 웨이포인트에서 재시도합니다. 다른 경로로 소환하지 않습니다.")]
    public bool retryAtFirstWaypoint = true;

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

        // CSV 웨이브 외의 스킬/외부 호출도 실제 생성 전에 B로 통일합니다.
        string spawnSceneName = gameObject.scene.name
            .Replace(" ", "").Replace("_", "");
        bool isStage3Boss =
            string.Equals(spawnSceneName, "Stage3", StringComparison.OrdinalIgnoreCase) &&
            (enemyID == 20051 || enemyID == 20052);

        if (isStage3Boss)
        {
            if (showDebugLog && pathIdx != 1)
                Debug.Log($"[Waypoints] Stage 3 보스 {enemyID}: 요청 경로 {pathIdx} → B(1)로 고정", this);
            pathIdx = 1;
        }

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

        // 요청된 A/B 경로의 소환 위치만 사용합니다.
        if (!TryGetSpawnPosition(pathIdx, targetPath, out Vector3 requestedPosition))
            return;

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = prefabAgent.agentTypeID,
            areaMask = prefabAgent.areaMask
        };

        string sourceDescription = "SpawnPoints[" + pathIdx + "]";
        bool found = TryFindSpawnNavMesh(requestedPosition, filter,
            out Vector3 finalPosition, out string reason);

        // 같은 경로의 첫 웨이포인트만 예비 소환점으로 사용.
        // 다른 경로로 자동 변경하면 CSV의 A/B 배치가 깨지므로 금지합니다.
        if (!found && retryAtFirstWaypoint && targetPath[0] != null &&
            Vector3.Distance(requestedPosition, targetPath[0].position) > 0.01f)
        {
            Vector3 backup = targetPath[0].position;
            if (TryFindSpawnNavMesh(backup, filter, out Vector3 backupPosition,
                out string backupReason))
            {
                found = true;
                finalPosition = backupPosition;
                sourceDescription = "같은 경로의 첫 번째 웨이포인트 (예비 소환점)";
                Debug.LogWarning(
                    $"[Waypoints] {(pathIdx == 0 ? "A" : "B")} 경로의 " +
                    $"SpawnPoint 탐색 실패. 동일 경로 Waypoint[0]에서 대신 소환.\n" +
                    $"원래 위치={requestedPosition}, 원인={reason}\n" +
                    $"대체 위치={backupPosition}", this);
            }
            else
            {
                reason += $"\n첫 번째 웨이포인트 재검색도 실패: " +
                          $"위치={backup}, 상세={backupReason}";
            }
        }

        if (!found)
        {
            Debug.LogError(
                $"[Waypoints] 스폰 위치 NavMesh 탐색 실패! Enemy={enemyID} " +
                $"경로={(pathIdx == 0 ? "A" : "B")}\n" +
                $"Spawn={requestedPosition}, AgentType={prefabAgent.agentTypeID}\n" +
                $"반경={navMeshSearchRadius}, 수평허용={maxHorizontalDifference}, " +
                $"높이허용={maxHeightDifference}\n원인={reason}\n" +
                "NavMeshSurface의 Agent Type/Bake와 해당 경로 SpawnPoint를 확인하세요.", this);
            return;
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[Waypoints] 소환 위치 검사 성공\n" +
                $"Enemy ID: {enemyID}\n" +
                $"Path: {(pathIdx == 0 ? "A" : "B")}\n" +
                $"요청 위치: {requestedPosition}\n" +
                $"NavMesh 위치: {finalPosition}\n" +
                $"사용 위치: {sourceDescription}",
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

        // 웜 프리팹의 물리 설정이 잘못 저장되어 있어도,
        // 인스턴스에 생성 직후 안전한 Rigidbody 설정을 적용합니다.
        // NavMeshAgent가 이동을 담당하고 Rigidbody는 트리거 충돌만 처리합니다.
        if (enemyID >= 20011 && enemyID <= 20013)
        {
            ConfigureWormPhysics(enemyObject, enemyID);
        }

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

    private void ConfigureWormPhysics(GameObject enemyObject, int enemyID)
    {
        Rigidbody body = enemyObject.GetComponent<Rigidbody>();
        if (body != null)
        {
            // 비운동학적 Rigidbody + FreezeAll은 NavMeshAgent 이동을 막을 수 있음.
            body.isKinematic = true;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
        }

        Animator[] animators = enemyObject.GetComponentsInChildren<Animator>(true);
        foreach (Animator animator in animators)
        {
            if (animator != null)
                animator.applyRootMotion = false;
        }

        if (showDebugLog)
        {
            string state = body == null ? "Rigidbody 없음" :
                $"Kinematic={body.isKinematic}, Gravity={body.useGravity}, Constraints={body.constraints}";
            Debug.Log($"[Waypoints] Worm 물리 초기화 Enemy={enemyID} Path={(enemyObject.GetComponent<MonsterMovement>().pathIndex == 0 ? "A" : "B")} / {state}", enemyObject);
        }
    }

    private bool TryFindSpawnNavMesh(Vector3 requested, NavMeshQueryFilter filter,
        out Vector3 result, out string reason)
    {
        result = requested;
        reason = "검색된 NavMesh가 없습니다.";

        float bestScore = float.PositiveInfinity;
        float step = Mathf.Max(0.1f, heightProbeStep);
        int steps = Mathf.CeilToInt(maxHeightDifference / step);
        bool sampled = false;
        float nearestHorizontal = float.PositiveInfinity;
        float nearestVertical = float.PositiveInfinity;
        Vector3 nearestSurface = Vector3.zero;
        float nearestScore = float.PositiveInfinity;

        // 원본 높이를 중심으로 상하 반복 탐색하며 최적 후보 선택.
        for (int i = -steps; i <= steps; i++)
        {
            Vector3 probe = requested + Vector3.up * (i * step);
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit,
                Mathf.Max(0.05f, navMeshSearchRadius), filter))
                continue;

            sampled = true;
            float flat = Vector2.Distance(
                new Vector2(requested.x, requested.z),
                new Vector2(hit.position.x, hit.position.z));
            float height = Mathf.Abs(requested.y - hit.position.y);

            float candidateScore = flat * 4f + height;
            if (candidateScore < nearestScore)
            {
                nearestScore = candidateScore;
                nearestSurface = hit.position;
            }
            nearestHorizontal = Mathf.Min(nearestHorizontal, flat);
            nearestVertical = Mathf.Min(nearestVertical, height);

            if (flat > maxHorizontalDifference || height > maxHeightDifference)
                continue;

            if (candidateScore >= bestScore)
                continue;

            result = hit.position;
            bestScore = candidateScore;
        }

        if (!float.IsPositiveInfinity(bestScore))
        {
            reason = "성공";
            return true;
        }

        reason = sampled
            ? $"NavMesh는 발견했지만 허용 범위 밖입니다. " +
              $"가장 근접한 점수의 후보={nearestSurface}, " +
              $"최소 수평거리={nearestHorizontal:F2}, " +
              $"최소 높이차={nearestVertical:F2}. " +
              "(두 최솟값은 다른 후보에서 나왔을 수 있음)"
            : "해당 Agent Type/Area Mask의 NavMesh를 찾지 못했습니다. " +
              "해당 씬 NavMeshSurface를 Bake하고 SpawnPoint 좌표를 확인하세요.";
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
        Transform expectedParent = pathIdx == 0 ? leftWayPoints : rightWayPoints;
        Transform otherParent = pathIdx == 0 ? rightWayPoints : leftWayPoints;

        if (spawnPoints != null && spawnPoints.Length > pathIdx &&
            spawnPoints[pathIdx] != null)
        {
            Transform spawn = spawnPoints[pathIdx];
            // Stage 3 씬에서 SpawnPoints[0/1]에 경로 부모 자체가 저장된 경우가 있습니다.
            // 부모 Transform의 원점을 소환점으로 쓰지 말고 해당 A/B 첫 포인트를 사용.
            if (spawn == expectedParent)
            {
                if (targetPath == null || targetPath.Length == 0 || targetPath[0] == null)
                {
                    Debug.LogError($"[Waypoints] 경로 {(pathIdx == 0 ? "A" : "B")}의 첫 번째 포인트가 없습니다.", this);
                    return false;
                }
                spawnPosition = targetPath[0].position;
                Debug.LogWarning($"[Stage3 A/B] SpawnPoints[{pathIdx}]에 '{spawn.name}' 부모가 연결되어 있어 " +
                                 $"실제 첫 번째 자식 '{targetPath[0].name}'에서 소환합니다. " +
                                 "가능하면 Inspector에서 개별 SpawnPoint로 변경하세요.", this);
                return true;
            }
            if (spawn == otherParent)
            {
                Debug.LogError($"[Waypoints] SpawnPoints[{pathIdx}]에 반대 경로의 부모가 연결되었습니다. " +
                               "A/B 소환점 연결을 확인하세요.", this);
                return false;
            }

            // A 슬롯에 B의 자식을, B 슬롯에 A의 자식을 연결한 경우 차단.
            if (otherParent != null && spawn.IsChildOf(otherParent))
            {
                Debug.LogError(
                    $"[Waypoints] SpawnPoints[{pathIdx}]의 '{spawn.name}'은 " +
                    $"{otherParent.name} 아래에 있습니다. " +
                    $"{(pathIdx == 0 ? "A" : "B")} 경로 소환점으로 다시 연결하세요.", this);
                return false;
            }

            // 같은 오브젝트를 A/B에 중복 연결하면 양쪽 소환점이 같아집니다.
            int otherIdx = 1 - pathIdx;
            if (spawnPoints.Length > otherIdx && spawnPoints[otherIdx] == spawn)
            {
                Debug.LogError(
                    "[Waypoints] SpawnPoints[0]과 [1]에 똑같은 오브젝트가 연결되어 있습니다. " +
                    "A와 B에는 별도 소환점을 지정하세요.", this);
                return false;
            }

            spawnPosition = spawn.position;
            if (showDebugLog)
                Debug.Log($"[Waypoints] {(pathIdx == 0 ? "A" : "B")} 소환점 " +
                    $"{spawn.name}, 부모={spawn.parent?.name ?? "없음"}, 위치={spawnPosition}", this);
            return true;
        }

        if (targetPath == null || targetPath.Length == 0 || targetPath[0] == null)
        {
            Debug.LogError("[Waypoints] 소환점과 첫 번째 웨이포인트 모두 없습니다.", this);
            return false;
        }

        Debug.LogWarning(
            $"[Waypoints] SpawnPoints[{pathIdx}]가 비어 있어 " +
            $"{expectedParent?.name ?? "해당 경로"}의 첫 번째 웨이포인트를 사용합니다.", this);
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
