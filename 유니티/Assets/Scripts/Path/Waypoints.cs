using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }
    public static Transform[] path1Points = new Transform[0];
    public static Transform[] path2Points = new Transform[0];

    [Header("경로 설정")]
    public Transform path1Parent; public Transform path2Parent;
    public GameObject[] enemyPrefabs; public Transform[] spawnPoints;

    [Header("UI 제어")]
    public GameObject gameplayUI; public GameObject stageClearUI;
    public GameObject waveSkipButtonObject;

    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();
    private LineRenderer lineRenderer;
    private bool isIntermissionActive = false; private bool skipRequested = false;

    void Awake() { Instance = this; LoadPaths(); SetupLineRenderer(); }
    void Start()
    {
        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);
        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);
        Time.timeScale = 1f;
        Invoke("StartWaveSystem", 0.25f);
    }

    void StartWaveSystem()
    {
        if (DataManager.instance == null || GameManager.instance == null) return;
        string currentSceneName = SceneManager.GetActiveScene().name;
        int calculatedStageID = currentSceneName.Contains("Stage 2") ? 40001 : currentSceneName.Contains("Stage 3") ? 40002 : 40000;
        GameManager.instance.currentStageID = calculatedStageID;

        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == calculatedStageID);
        uniqueWaveIDs.Clear();
        foreach (var wave in myStageWaves) { if (!uniqueWaveIDs.Contains(wave.ID)) uniqueWaveIDs.Add(wave.ID); }
        uniqueWaveIDs.Sort();

        if (uniqueWaveIDs.Count > 0) StartCoroutine(WaveMasterLoop());
    }

    IEnumerator WaveMasterLoop()
    {
        yield return new WaitForSeconds(1f);

        for (int w = 0; w < uniqueWaveIDs.Count; w++)
        {
            if (GameManager.instance.isGameOver) yield break;
            int currentWaveID = uniqueWaveIDs[w];

            GameManager.instance.currentWaveIndex = w + 1;

            // ★ [동기화 핵심]: 게임매니저에 현재 켜진 진짜 웨이브 고유ID(50000, 50001 등) 주입!
            GameManager.instance.currentWaveID = currentWaveID;

            List<WaveData> subSpawns = myStageWaves.FindAll(x => x.ID == currentWaveID);
            WaveData masterWaveData = subSpawns[0];

            // ── [1단계: 진행 시간 전투 구역] ──
            List<Coroutine> activeSpawns = new List<Coroutine>();
            foreach (var spawn in subSpawns) { if (spawn.Enemy_Count > 0) activeSpawns.Add(StartCoroutine(SpawnSequence(spawn))); }
            foreach (var spawnCoroutine in activeSpawns) yield return spawnCoroutine;

            float maxWaveDuration = masterWaveData.Wave_Time;
            float battleTimer = 0f;
            while (battleTimer < maxWaveDuration)
            {
                if (GameManager.instance.isGameOver) yield break;
                battleTimer += Time.deltaTime; yield return null;
            }

            // ── [2단계: 정식 대기 시간 진입 & 버튼 스킵 활성화] ──
            isIntermissionActive = true; skipRequested = false;
            if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(true);

            float intermissionDuration = masterWaveData.Wave_Intermission;
            float intermissionTimer = 0f;
            while (intermissionTimer < intermissionDuration)
            {
                if (GameManager.instance.isGameOver) yield break;
                if (skipRequested) break;
                intermissionTimer += Time.deltaTime; yield return null;
            }

            if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);
            isIntermissionActive = false;
        }

        while (GameObject.FindGameObjectsWithTag("Enemy").Length > 0) { if (GameManager.instance.isGameOver) yield break; yield return new WaitForSeconds(0.5f); }
        if (gameplayUI != null) gameplayUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(true);
        Time.timeScale = 0f; GameManager.instance.TriggerStageClear();
    }

    public void OnClick_SkipIntermission() { if (isIntermissionActive) skipRequested = true; }

    IEnumerator SpawnSequence(WaveData wave)
    {
        int pathIndex = wave.ENM_SPP > 0 ? Mathf.Clamp(wave.ENM_SPP - 1, 0, spawnPoints.Length - 1) : Mathf.Clamp(wave.Wave_Type - 1, 0, spawnPoints.Length - 1);
        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;
            SpawnEnemyByID(wave.Enemy_ID, pathIndex);
            if (i < wave.Enemy_Count - 1) yield return new WaitForSeconds(wave.Spawn_Interval);
        }
    }

    void SpawnEnemyByID(int enemyId, int pathIndex)
    {
        GameObject targetPrefab = null;
        foreach (GameObject prefab in enemyPrefabs) { Enemy e = prefab.GetComponent<Enemy>(); if (e != null && e.enemyID == enemyId) { targetPrefab = prefab; break; } }
        if (targetPrefab == null && enemyPrefabs.Length > 0) targetPrefab = enemyPrefabs[0];
        if (targetPrefab == null) return;

        GameObject enemyObj = Instantiate(targetPrefab, spawnPoints[pathIndex].position, spawnPoints[pathIndex].rotation);
        enemyObj.GetComponent<Enemy>().enemyID = enemyId;
        enemyObj.GetComponent<MonsterMovement>().pathIndex = pathIndex;
    }

    void LoadPaths()
    {
        if (path1Parent != null) { path1Points = new Transform[path1Parent.childCount]; for (int i = 0; i < path1Points.Length; i++) path1Points[i] = path1Parent.GetChild(i); }
        if (path2Parent != null) { path2Points = new Transform[path2Parent.childCount]; for (int i = 0; i < path2Parent.childCount; i++) path2Points[i] = path2Parent.GetChild(i); }
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null && path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pos = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++) pos[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            lineRenderer.SetPositions(pos);
        }
    }
}