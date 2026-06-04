using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement; // ★ 씬 이름을 실시간으로 읽어오기 위해 필수로 추가

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    // 다른 스크립트(MonsterMovement 등)에서 안전하게 참조할 수 있도록 static으로 유지하되 기본 초기화
    public static Transform[] path1Points = new Transform[0];
    public static Transform[] path2Points = new Transform[0];

    [Header("경로 부모 오브젝트")]
    public Transform path1Parent;
    public Transform path2Parent;

    [Header("적 프리팹 리스트 (인스펙터에 에너미 프리팹 전체 드래그)")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;

    [Header("★ 스테이지 클리어 UI 및 캔버스 제어")]
    public GameObject gameplayUI;
    public GameObject stageClearUI;

    private List<WaveData> myStageWaves = new List<WaveData>();
    private LineRenderer lineRenderer;

    void Awake()
    {
        LoadPaths();
        SetupLineRenderer();
    }

    void Start()
    {
        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        Time.timeScale = 1f;

        // ★ [핵심 보정] 데이터매니저가 숨은 유령 문자까지 완전히 도려내고 
        // 테이블을 안전하게 적재할 수 있도록 안전 마진 타임을 0.25초로 살짝 늘려 확실하게 연동합니다.
        Invoke("StartWaveSystem", 0.25f);
    }

    /// <summary>
    /// 현재 씬 이름을 기반으로 엑셀 시트의 Stage_ID를 자동 역산하여 안전하게 필터링합니다.
    /// </summary>
    void StartWaveSystem()
    {
        if (DataManager.instance == null)
        {
            Debug.LogError("[WaveSystem] 에러: DataManager 인스턴스를 씬에서 찾을 수 없습니다!");
            return;
        }
        if (GameManager.instance == null)
        {
            Debug.LogError("[WaveSystem] 에러: GameManager 인스턴스를 씬에서 찾을 수 없습니다!");
            return;
        }

        // 1. 현재 열려 있는 활성화된 유니티 씬의 이름을 문자열로 추출합니다. (Ex: "Stage 1", "Stage 2")
        string currentSceneName = SceneManager.GetActiveScene().name;

        // 2. 기본값은 스테이지 1의 ID(40000)로 세팅해 둡니다.
        int calculatedStageID = 40000;

        // 3. 문자열 검사를 통해 씬 이름에 따라 엑셀의 4만 번대 고유 ID를 톱니바퀴처럼 매칭합니다.
        if (currentSceneName.Contains("Stage 1") || currentSceneName.Contains("stage1"))
        {
            calculatedStageID = 40000; // 엑셀 시트 상의 Stage_1
        }
        else if (currentSceneName.Contains("Stage 2") || currentSceneName.Contains("stage2"))
        {
            calculatedStageID = 40001; // 엑셀 시트 상의 Stage_2
        }
        else if (currentSceneName.Contains("Stage 3") || currentSceneName.Contains("stage3"))
        {
            calculatedStageID = 40002; // 엑셀 시트 상의 Stage_3
        }
        else
        {
            // 예외 방어코드: 만약 씬 이름이 특이하다면 기존 GameManager의 값 백업용 활용
            calculatedStageID = GameManager.instance.currentStageID >= 40000 ? GameManager.instance.currentStageID : 40000;
        }

        // 4. 안전장치: GameManager의 데이터 싱크도 똑같이 일치시켜 줍니다.
        GameManager.instance.currentStageID = calculatedStageID;

        // 5. 이중 예외 검증: 만약 DataManager 내부에 테이블이 비어있다면 가동 차단
        if (DataManager.instance.waveTable == null || DataManager.instance.waveTable.Count == 0)
        {
            Debug.LogError("[WaveSystem] 에러: DataManager의 waveTable이 비어있습니다! CSV 인덱스 파싱을 다시 점검해야 합니다.");
            return;
        }

        // 6. 엑셀 웨이브 마스터 테이블에서 현재 계산된 스테이지 고유 ID와 일치하는 데이터만 싹 필터링합니다!
        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == calculatedStageID);

        // 7. 데이터가 꼬이지 않게 ID 정렬(오름차순)을 수행합니다.
        myStageWaves.Sort((a, b) => a.ID.CompareTo(b.ID));

        Debug.Log($"<color=lime><b>[씬 웨이브 자동 동기화 완료]</b></color> 현재 씬 이름: [{currentSceneName}] ➡️ 타겟 엑셀 ID: [{calculatedStageID}] ➡️ 로드된 웨이브 수: {myStageWaves.Count}개");

        if (myStageWaves.Count > 0)
        {
            StartCoroutine(WaveMasterLoop());
        }
        else
        {
            Debug.LogError($"[WaveSystem] 에러: 스테이지 ID {calculatedStageID}번에 매칭되는 웨이브 데이터가 테이블에 한 줄도 발견되지 않았습니다!");
        }
    }

    IEnumerator WaveMasterLoop()
    {
        yield return new WaitForSeconds(1.5f);

        bool enemyActuallySpawned = false;

        for (int i = 0; i < myStageWaves.Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;

            WaveData wave = myStageWaves[i];
            GameManager.instance.currentWaveIndex = i + 1;

            if (wave.Is_Boss)
            {
                Debug.LogWarning($"<color=red><b>⚠️ [BOSS WAVE WARNING] ⚠️</b></color> 보스가 등장하는 웨이브입니다! (적 ID: {wave.Enemy_ID})");
            }

            yield return new WaitForSeconds(wave.Wave_Intermission);

            if (GameManager.instance.isGameOver) yield break;

            if (wave.Enemy_Count > 0) enemyActuallySpawned = true;

            yield return StartCoroutine(SpawnSequence(wave));
        }

        if (enemyActuallySpawned)
        {
            while (true)
            {
                GameObject[] remainingEnemies = GameObject.FindGameObjectsWithTag("Enemy");
                if (remainingEnemies.Length == 0) break;
                yield return new WaitForSeconds(0.5f);
            }
        }

        if (gameplayUI != null) gameplayUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(true);

        Time.timeScale = 0f;
        GameManager.instance.TriggerStageClear();
    }

    IEnumerator SpawnSequence(WaveData wave)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[WaveSystem] 인스펙터 창에 Spawn Points 가 단 한 개도 연결되어 있지 않습니다!");
            yield break;
        }

        int pathIndex = Mathf.Clamp(wave.Wave_Type - 1, 0, spawnPoints.Length - 1);

        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;
            SpawnEnemyByID(wave.Enemy_ID, pathIndex);
            yield return new WaitForSeconds(wave.Spawn_Interval);
        }
    }

    void SpawnEnemyByID(int enemyId, int pathIndex)
    {
        GameObject targetPrefab = null;
        foreach (GameObject prefab in enemyPrefabs)
        {
            Enemy enemyScript = prefab.GetComponent<Enemy>();
            if (enemyScript != null && enemyScript.enemyID == enemyId)
            {
                targetPrefab = prefab;
                break;
            }
        }

        if (targetPrefab == null && enemyPrefabs.Length > 0) targetPrefab = enemyPrefabs[0];
        if (targetPrefab == null) return;

        Transform spawnPoint = spawnPoints[pathIndex];
        GameObject enemyObj = Instantiate(targetPrefab, spawnPoint.position, spawnPoint.rotation);

        Enemy enemy = enemyObj.GetComponent<Enemy>();
        if (enemy != null) enemy.enemyID = enemyId;

        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null) movement.pathIndex = pathIndex;
    }

    void LoadPaths()
    {
        if (path1Parent != null)
        {
            path1Points = new Transform[path1Parent.childCount];
            for (int i = 0; i < path1Points.Length; i++)
                path1Points[i] = path1Parent.GetChild(i);
        }
        else
        {
            path1Points = new Transform[0];
        }

        if (path2Parent != null)
        {
            path2Points = new Transform[path2Parent.childCount];
            for (int i = 0; i < path2Points.Length; i++)
                path2Points[i] = path2Parent.GetChild(i);
        }
        else
        {
            path2Points = new Transform[0];
        }
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null && path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pathPositions = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++)
                pathPositions[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            lineRenderer.SetPositions(pathPositions);
        }

        if (lineRenderer != null)
        {
            lineRenderer.startWidth = 0.3f;
            lineRenderer.endWidth = 0.3f;
        }
    }
}