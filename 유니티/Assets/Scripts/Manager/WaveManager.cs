using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("UI 제어")]
    public GameObject stageClearUI;
    public GameObject waveSkipButtonObject;

    [Header("HP바 UI 연결")]
    public BaseHPBarUI hpBarUI;

    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();
    private bool isIntermissionActive = false;
    private bool skipRequested = false;
    private bool battleSkipRequested = false;

    public float ElapsedTime { get; private set; } = 0f;
    private bool isTimerRunning = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        StopAllCoroutines();
        isTimerRunning = false;

        if (stageClearUI == null)
        {
            stageClearUI = GameObject.Find("VictoryScreen");
        }

        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

        Time.timeScale = 1f;

        if (hpBarUI == null) hpBarUI = FindFirstObjectByType<BaseHPBarUI>();

        if (GameManager.instance != null)
        {
            GameManager.instance.isGameOver = false;
        }

        Invoke("StartWaveSystem", 0.3f);
    }

    void Update()
    {
        if (isTimerRunning)
            ElapsedTime += Time.deltaTime;
    }

    void StartWaveSystem()
    {
        if (DataManager.instance == null || GameManager.instance == null)
        {
            Invoke("StartWaveSystem", 0.1f);
            return;
        }

        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

        string sceneName = SceneManager.GetActiveScene().name;
        int stageID = 40000;

        if (sceneName.Equals("Stage 3") || sceneName.Contains("Stage 3") || sceneName.Contains("Stage3"))
        {
            stageID = 40002;
        }
        else if (sceneName.Equals("Stage 2") || sceneName.Contains("Stage 2") || sceneName.Contains("Stage2"))
        {
            stageID = 40001;
        }
        else
        {
            stageID = 40000;
        }

        GameManager.instance.currentStageID = stageID;

        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == stageID);

        if (myStageWaves == null || myStageWaves.Count == 0)
        {
            Debug.LogError($"<color=red><b>[WaveManager]</b></color> 스테이지 ID ({stageID})에 해당하는 웨이브 데이터가 없습니다!");
            return;
        }

        uniqueWaveIDs.Clear();
        foreach (var wave in myStageWaves)
        {
            if (!uniqueWaveIDs.Contains(wave.ID))
                uniqueWaveIDs.Add(wave.ID);
        }

        uniqueWaveIDs.Sort();
        GameManager.instance.totalWaves = uniqueWaveIDs.Count;

        ElapsedTime = 0f;
        isTimerRunning = true;

        Debug.Log($"<color=cyan><b>[WaveManager]</b></color> 스테이지 ID {stageID} (씬: {sceneName}) 웨이브 데이터 로드 성공! 총 웨이브: {uniqueWaveIDs.Count}");

        if (uniqueWaveIDs.Count > 0)
            StartCoroutine(ReadyAndStartWaveLoop());
    }

    IEnumerator ReadyAndStartWaveLoop()
    {
        float prepTimer = 2.5f;

        while (prepTimer > 0f)
        {
            if (GameManager.instance != null && GameManager.instance.isGameOver) yield break;

            if (hpBarUI != null)
                hpBarUI.SetTimer(prepTimer);

            prepTimer -= Time.deltaTime;
            yield return null;
        }

        if (hpBarUI != null) hpBarUI.SetTimer(0f);

        StartCoroutine(WaveMasterLoop());
    }

    IEnumerator WaveMasterLoop()
    {
        for (int w = 0; w < uniqueWaveIDs.Count; w++)
        {
            if (GameManager.instance.isGameOver) yield break;

            int currentWaveID = uniqueWaveIDs[w];
            GameManager.instance.currentWaveIndex = w + 1;
            GameManager.instance.currentWaveID = currentWaveID;

            List<WaveData> subSpawns = myStageWaves.FindAll(x => x.ID == currentWaveID);

            foreach (var spawn in subSpawns)
            {
                if (spawn.Enemy_Count > 0)
                    StartCoroutine(SpawnSequence(spawn));
            }

            battleSkipRequested = false;
            float battleTimer = subSpawns[0].Wave_Time;
            if (hpBarUI != null) hpBarUI.SetTimer(battleTimer);

            while (battleTimer > 0f)
            {
                if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
                if (battleSkipRequested) break;

                bool isLastWave = (w >= uniqueWaveIDs.Count - 1);

                if (GameObject.FindGameObjectsWithTag("Enemy").Length == 0)
                    break;

                if (!isLastWave && battleTimer <= 20f && waveSkipButtonObject != null && !waveSkipButtonObject.activeSelf)
                    waveSkipButtonObject.SetActive(true);

                if (hpBarUI != null) hpBarUI.SetTimer(battleTimer);

                battleTimer -= Time.deltaTime;
                yield return null;
            }

            battleSkipRequested = false;
            if (hpBarUI != null) hpBarUI.SetTimer(0f);
            if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

            if (w >= uniqueWaveIDs.Count - 1) break;

            isIntermissionActive = true;
            skipRequested = false;

            float intermissionTimer = subSpawns[0].Wave_Intermission;
            int lastDisplayedSecond = -1;

            while (intermissionTimer > 0f)
            {
                if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
                if (skipRequested) break;

                if (hpBarUI != null) hpBarUI.SetTimer(intermissionTimer);

                int currentSecond = Mathf.CeilToInt(intermissionTimer);
                if (currentSecond != lastDisplayedSecond && currentSecond <= (int)subSpawns[0].Wave_Intermission)
                {
                    lastDisplayedSecond = currentSecond;
                    if (hpBarUI != null) hpBarUI.PlayTimerPunch();
                }

                intermissionTimer -= Time.deltaTime;
                yield return null;
            }

            if (hpBarUI != null)
            {
                hpBarUI.SetTimer(0f);
                hpBarUI.PlayTimerPunch();
            }

            yield return new WaitForSeconds(0.3f);
            isIntermissionActive = false;
        }

        while (GameObject.FindGameObjectsWithTag("Enemy").Length > 0)
        {
            if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
            yield return new WaitForSeconds(0.5f);
        }

        isTimerRunning = false;

        string scene = SceneManager.GetActiveScene().name;
        string key = $"BestTime_{scene}";
        float savedBest = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (ElapsedTime < savedBest)
        {
            PlayerPrefs.SetFloat(key, ElapsedTime);
            PlayerPrefs.Save();
        }

        if (stageClearUI != null) stageClearUI.SetActive(true);
        GameManager.instance.TriggerStageClear();
    }

    public void OnClick_SkipIntermission()
    {
        if (isIntermissionActive) skipRequested = true;
        else battleSkipRequested = true;
    }

    IEnumerator SpawnSequence(WaveData wave)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        float waitTime = 0f;

        // ── 1. 현재 씬에 가동 중인 웨이포인트 시스템 탐색 ──
        while (Waypoints_Stage2.Instance == null && Waypoints.Instance == null &&
               FindFirstObjectByType<Waypoints_Stage2>() == null && FindFirstObjectByType<Waypoints>() == null)
        {
            waitTime += 0.05f;
            if (waitTime > 3f)
            {
                Debug.LogError($"<color=red><b>[WaveManager 오류]</b></color> 씬({sceneName})에서 유효한 웨이포인트 스크립트를 찾지 못했습니다!");
                yield break;
            }
            yield return new WaitForSeconds(0.05f);
        }

        int pathIndex = wave.ENM_SPP > 0 ? wave.ENM_SPP - 1 : wave.Wave_Type - 1;

        // ── 2. 스마트 자동 탐색 기반 스폰 (Waypoints_Stage2 1순위, 없으면 Waypoints 자동 전환) ──
        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance != null && GameManager.instance.isGameOver) yield break;

            Waypoints_Stage2 wp2 = Waypoints_Stage2.Instance ?? FindFirstObjectByType<Waypoints_Stage2>();
            Waypoints wp1 = Waypoints.Instance ?? FindFirstObjectByType<Waypoints>();

            if (wp2 != null)
            {
                wp2.SpawnEnemy(wave.Enemy_ID, pathIndex);
            }
            else if (wp1 != null)
            {
                wp1.SpawnEnemy(wave.Enemy_ID, pathIndex);
            }

            if (i < wave.Enemy_Count - 1)
                yield return new WaitForSeconds(wave.Spawn_Interval);
        }

        SFXManager.Instance?.PlaySpawnSFX(0);
    }

    public void ResetWaveManager()
    {
        ElapsedTime = 0f;
        isTimerRunning = false;
        isIntermissionActive = false;
        skipRequested = false;
        battleSkipRequested = false;

        GameObject[] activeEnemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in activeEnemies)
        {
            if (enemy != null) Destroy(enemy);
        }

        Debug.Log("<color=cyan><b>[WaveManager 초기화 완료]</b></color> 이전 판 데이터 완전 소독 완료.");
    }
}