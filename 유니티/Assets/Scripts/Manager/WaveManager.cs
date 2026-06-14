using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : 웨이브 흐름, 타이머, 인터미션, 스킵 버튼을 관리하는 매니저
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("UI 제어")]
    public GameObject stageClearUI;
    public GameObject waveSkipButtonObject;

    [Header("HP바 UI 연결")]
    public BaseHPBarUI hpBarUI;

    // 내부 상태
    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();
    private bool isIntermissionActive = false;
    private bool skipRequested = false;
    private bool battleSkipRequested = false;

    // 경과 시간 (결과 화면에서 사용)
    public float ElapsedTime { get; private set; } = 0f;
    private bool isTimerRunning = false;

    void Awake() { Instance = this; }

    void Start()
    {
        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);
        Time.timeScale = 1f;

        if (hpBarUI == null) hpBarUI = FindFirstObjectByType<BaseHPBarUI>();

        Invoke("StartWaveSystem", 0.25f);
    }

    void Update()
    {
        // 경과 시간 누적
        if (isTimerRunning)
            ElapsedTime += Time.deltaTime;
    }

    void StartWaveSystem()
    {
        // DataManager/GameManager 준비 안 됐으면 재시도
        if (DataManager.instance == null || GameManager.instance == null)
        {
            Invoke("StartWaveSystem", 0.1f);
            return;
        }

        // Skip 버튼 확실히 끄기
        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

        string sceneName = SceneManager.GetActiveScene().name;
        int stageID = sceneName.Contains("Stage 2") ? 40001
                    : sceneName.Contains("Stage 3") ? 40002
                    : 40000;
        GameManager.instance.currentStageID = stageID;

        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == stageID);
        uniqueWaveIDs.Clear();
        foreach (var wave in myStageWaves)
            if (!uniqueWaveIDs.Contains(wave.ID)) uniqueWaveIDs.Add(wave.ID);
        uniqueWaveIDs.Sort();

        GameManager.instance.totalWaves = uniqueWaveIDs.Count;

        ElapsedTime = 0f;
        isTimerRunning = true;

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
            GameManager.instance.currentWaveID = currentWaveID;

            List<WaveData> subSpawns = myStageWaves.FindAll(x => x.ID == currentWaveID);
            WaveData masterWaveData = subSpawns[0];

            // ── 1단계: 적 스폰 (타이머와 동시 시작) ──
            foreach (var spawn in subSpawns)
                if (spawn.Enemy_Count > 0)
                    StartCoroutine(SpawnSequence(spawn));

            // ── 2단계: 전투 타이머 카운트다운 ──
            battleSkipRequested = false;
            float battleTimer = masterWaveData.Wave_Time;
            if (hpBarUI != null) hpBarUI.SetTimer(battleTimer);

            while (battleTimer > 0f)
            {
                if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
                if (battleSkipRequested) break;

                bool isLastWave = (w >= uniqueWaveIDs.Count - 1);

                // 마지막 웨이브에서 적 전멸 시 즉시 클리어
                if (isLastWave && GameObject.FindGameObjectsWithTag("Enemy").Length == 0)
                    break;

                // 마지막 웨이브가 아닐 때만 스킵 버튼 표시
                if (!isLastWave && battleTimer <= 20f && waveSkipButtonObject != null && !waveSkipButtonObject.activeSelf)
                    waveSkipButtonObject.SetActive(true);

                if (hpBarUI != null) hpBarUI.SetTimer(battleTimer);

                battleTimer -= Time.deltaTime;
                yield return null;
            }

            battleSkipRequested = false;
            if (hpBarUI != null) hpBarUI.SetTimer(0f);
            if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

            // ── 3단계: 인터미션 카운트다운 ──
            if (w >= uniqueWaveIDs.Count - 1) break;

            isIntermissionActive = true;
            skipRequested = false;

            float intermissionTimer = masterWaveData.Wave_Intermission;
            int lastDisplayedSecond = -1;

            while (intermissionTimer > 0f)
            {
                if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
                if (skipRequested) break;

                if (hpBarUI != null) hpBarUI.SetTimer(intermissionTimer);

                int currentSecond = Mathf.CeilToInt(intermissionTimer);
                if (currentSecond != lastDisplayedSecond && currentSecond <= (int)masterWaveData.Wave_Intermission)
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

        // ── 4단계: 남은 적 처리 대기 후 클리어 ──
        while (GameObject.FindGameObjectsWithTag("Enemy").Length > 0)
        {
            if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
            yield return new WaitForSeconds(0.5f);
        }

        // 경과 시간 정지
        isTimerRunning = false;

        // 최고 기록 저장
        string scene = SceneManager.GetActiveScene().name;
        string key = $"BestTime_{scene}";
        float savedBest = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (ElapsedTime < savedBest)
        {
            PlayerPrefs.SetFloat(key, ElapsedTime);
            PlayerPrefs.Save();
        }

        BGMManager.Instance?.PlayVictoryBGM();

        if (stageClearUI != null) stageClearUI.SetActive(true);
        Time.timeScale = 0f;
        GameManager.instance.TriggerStageClear();
    }

    public void OnClick_SkipIntermission()
    {
        if (isIntermissionActive) skipRequested = true;
        else battleSkipRequested = true;
    }

    IEnumerator SpawnSequence(WaveData wave)
    {
        if (Waypoints.Instance == null) yield break;

        int pathIndex = wave.ENM_SPP > 0 ? wave.ENM_SPP - 1 : wave.Wave_Type - 1;

        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;
            Waypoints.Instance.SpawnEnemy(wave.Enemy_ID, pathIndex);
            if (i < wave.Enemy_Count - 1)
                yield return new WaitForSeconds(wave.Spawn_Interval);
        }

        SFXManager.Instance?.PlaySpawnSFX(0);
    }
}