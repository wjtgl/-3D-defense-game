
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

    [Header("CSV 데이터 검증")]
    [Tooltip("스테이지 테이블 Total_Waves 값. 0이면 비교를 생략합니다. 실제 웨이브 행 수를 임의로 잘라내지 않습니다.")]
    [Min(0)] public int expectedTotalWaves = 0;

    [Header("디버그")]
    public bool showSpawnDebug = true;

    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();

    private bool isIntermissionActive = false;
    private bool skipRequested = false;
    private bool battleSkipRequested = false;

    private int activeSpawnSequences = 0;
    private int currentStageID = 40000;

    // 스테이지별 보스가 웨이브에서 중복 소환되지 않도록 관리
    private readonly HashSet<int> spawnedStageBossIDs = new HashSet<int>();

    public float ElapsedTime { get; private set; } = 0f;
    private bool isTimerRunning = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        StopAllCoroutines();
        CancelInvoke();

        isTimerRunning = false;
        activeSpawnSequences = 0;
        spawnedStageBossIDs.Clear();

        if (stageClearUI == null)
        {
            stageClearUI = GameObject.Find("VictoryScreen");
        }

        if (stageClearUI != null)
            stageClearUI.SetActive(false);

        if (waveSkipButtonObject != null)
            waveSkipButtonObject.SetActive(false);

        Time.timeScale = 1f;

        if (hpBarUI == null)
            hpBarUI = FindFirstObjectByType<BaseHPBarUI>();

        if (GameManager.instance != null)
            GameManager.instance.isGameOver = false;

        Invoke(nameof(StartWaveSystem), 0.3f);
    }

    private void Update()
    {
        if (isTimerRunning && (GameManager.instance == null || !GameManager.instance.isGameOver))
            ElapsedTime += Time.deltaTime;
    }

    // ===================================================
    // 스테이지 확인
    // ===================================================

    private int GetCurrentStageID()
    {
        string sceneName =
            SceneManager.GetActiveScene().name;

        if (sceneName.Contains("Stage 3") ||
            sceneName.Contains("Stage3"))
        {
            return 40002;
        }

        if (sceneName.Contains("Stage 2") ||
            sceneName.Contains("Stage2"))
        {
            return 40001;
        }

        return 40000;
    }

    private void StartWaveSystem()
    {
        if (DataManager.instance == null ||
            GameManager.instance == null)
        {
            Invoke(nameof(StartWaveSystem), 0.1f);
            return;
        }

        if (DataManager.instance.waveTable == null)
        {
            Debug.LogError(
                "[WaveManager] CSV 웨이브 데이터가 없습니다."
            );
            return;
        }

        currentStageID = GetCurrentStageID();

        GameManager.instance.currentStageID =
            currentStageID;

        myStageWaves =
            DataManager.instance.waveTable.FindAll(
                x => x.Stage_ID == currentStageID
            );

        if (myStageWaves == null ||
            myStageWaves.Count == 0)
        {
            Debug.LogError(
                $"[WaveManager] 스테이지 {currentStageID} " +
                "웨이브 데이터 없음"
            );
            return;
        }

        uniqueWaveIDs.Clear();

        foreach (WaveData wave in myStageWaves)
        {
            if (!uniqueWaveIDs.Contains(wave.ID))
                uniqueWaveIDs.Add(wave.ID);
        }

        uniqueWaveIDs.Sort();

        // 새 CSV 데이터와 스테이지 테이블의 Total_Waves가 불일치해도
        // 웨이브를 강제로 잘라내지 않습니다. 마지막 보스가 누락될 수 있기 때문입니다.
        ValidateLoadedWaveData();

        GameManager.instance.totalWaves =
            uniqueWaveIDs.Count;

        ElapsedTime = 0f;
        isTimerRunning = true;

        Debug.Log(
            $"[WaveManager] 웨이브 로드 완료\n" +
            $"Stage ID: {currentStageID}\n" +
            $"Scene: {SceneManager.GetActiveScene().name}\n" +
            $"Total Waves: {uniqueWaveIDs.Count}"
        );

        StartCoroutine(ReadyAndStartWaveLoop());
    }

    // ===================================================
    // 변경된 CSV 데이터 검증 (ENM_SPP 1=A, 2=B, 3=랜덤)
    // ===================================================

    private void ValidateLoadedWaveData()
    {
        if (expectedTotalWaves > 0 && uniqueWaveIDs.Count != expectedTotalWaves)
        {
            Debug.LogWarning(
                $"[WaveManager] 스테이지 테이블과 웨이브 CSV의 수량이 다릅니다.\n" +
                $"Stage ID: {currentStageID}\n" +
                $"Total_Waves(Inspector): {expectedTotalWaves}\n" +
                $"웨이브 CSV 고유 ID 개수: {uniqueWaveIDs.Count}\n" +
                "데이터를 확인하세요. 현재는 CSV의 모든 웨이브를 진행합니다.", this);
        }

        int bossID = currentStageID == 40001 ? 20051 :
                     currentStageID == 40002 ? 20052 : -1;
        bool bossRowFound = false;
        int randomPathRows = 0;

        foreach (WaveData row in myStageWaves)
        {
            int csvPath = row.ENM_SPP > 0 ? row.ENM_SPP : row.Wave_Type;
            if (csvPath == 3) randomPathRows++;
            if (csvPath < 1 || csvPath > 3)
            {
                Debug.LogError(
                    $"[WaveManager] CSV 경로 값 오류: Stage={row.Stage_ID}, " +
                    $"Wave={row.ID}, Enemy={row.Enemy_ID}, " +
                    $"ENM_SPP={row.ENM_SPP}, Wave_Type={row.Wave_Type}. " +
                    "경로는 1(A), 2(B), 3(랜덤)만 지원합니다.", this);
            }
            if (row.Enemy_ID == bossID && row.Enemy_Count > 0)
                bossRowFound = true;
        }

        if (bossID != -1 && !bossRowFound)
        {
            Debug.LogWarning(
                $"[WaveManager] 스테이지 {currentStageID}에서 보스 {bossID}의 " +
                "소환 CSV 행을 찾지 못했습니다.", this);
        }

        if (showSpawnDebug)
        {
            Debug.Log($"[WaveManager] CSV 검증: Stage={currentStageID}, " +
                      $"고유 웨이브={uniqueWaveIDs.Count}, " +
                      $"랜덤(A/B) 소환 행={randomPathRows}, " +
                      $"보스 행 존재={(bossID == -1 ? "해당 없음" : bossRowFound.ToString())}", this);
        }
    }

    // ===================================================
    // 웨이브 준비
    // ===================================================

    private IEnumerator ReadyAndStartWaveLoop()
    {
        float prepTimer = 2.5f;

        while (prepTimer > 0f)
        {
            if (IsGameOver())
                yield break;

            if (hpBarUI != null)
                hpBarUI.SetTimer(prepTimer);

            prepTimer -= Time.deltaTime;
            yield return null;
        }

        if (hpBarUI != null)
            hpBarUI.SetTimer(0f);

        yield return StartCoroutine(WaveMasterLoop());
    }

    // ===================================================
    // 웨이브 메인
    // ===================================================

    private IEnumerator WaveMasterLoop()
    {
        for (int w = 0; w < uniqueWaveIDs.Count; w++)
        {
            if (IsGameOver())
            {
                isTimerRunning = false;
                yield break;
            }

            int waveID = uniqueWaveIDs[w];

            GameManager.instance.currentWaveIndex = w + 1;
            GameManager.instance.currentWaveID = waveID;

            List<WaveData> subSpawns =
                myStageWaves.FindAll(
                    x => x.ID == waveID
                );

            if (subSpawns.Count == 0)
                continue;

            battleSkipRequested = false;
            activeSpawnSequences = 0;

            // CSV의 같은 웨이브에 속한 몬스터 소환
            foreach (WaveData spawn in subSpawns)
            {
                if (spawn.Enemy_Count <= 0)
                    continue;

                activeSpawnSequences++;

                StartCoroutine(
                    SpawnSequenceWrapper(spawn)
                );
            }

            float battleTimer = subSpawns[0].Wave_Time;

            if (hpBarUI != null)
                hpBarUI.SetTimer(battleTimer);

            // 웨이브 전투 시간
            while (battleTimer > 0f)
            {
                if (IsGameOver())
                {
                    isTimerRunning = false;
                    yield break;
                }

                if (battleSkipRequested)
                    break;

                bool isLastWave =
                    w >= uniqueWaveIDs.Count - 1;

                // 몬스터 생성이 끝나고
                // 필드에 몬스터가 없어야 종료
                if (activeSpawnSequences == 0 &&
                    CountActiveEnemies() == 0)
                {
                    break;
                }

                if (!isLastWave &&
                    battleTimer <= 20f &&
                    waveSkipButtonObject != null &&
                    !waveSkipButtonObject.activeSelf)
                {
                    waveSkipButtonObject.SetActive(true);
                }

                if (hpBarUI != null)
                    hpBarUI.SetTimer(battleTimer);

                battleTimer -= Time.deltaTime;
                yield return null;
            }

            battleSkipRequested = false;

            if (hpBarUI != null)
                hpBarUI.SetTimer(0f);

            if (waveSkipButtonObject != null)
                waveSkipButtonObject.SetActive(false);

            bool isLast =
                w >= uniqueWaveIDs.Count - 1;

            if (isLast)
                break;

            // 웨이브 사이 대기
            isIntermissionActive = true;
            skipRequested = false;

            float intermissionTimer =
                subSpawns[0].Wave_Intermission;

            int lastDisplayedSecond = -1;

            while (intermissionTimer > 0f)
            {
                if (IsGameOver())
                {
                    isTimerRunning = false;
                    yield break;
                }

                if (skipRequested)
                    break;

                if (hpBarUI != null)
                    hpBarUI.SetTimer(intermissionTimer);

                int currentSecond =
                    Mathf.CeilToInt(intermissionTimer);

                if (currentSecond != lastDisplayedSecond &&
                    currentSecond <=
                    (int)subSpawns[0].Wave_Intermission)
                {
                    lastDisplayedSecond = currentSecond;

                    if (hpBarUI != null)
                        hpBarUI.PlayTimerPunch();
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

        // 모든 소환과 몬스터 처리가 완료될 때까지 대기
        while (activeSpawnSequences > 0 ||
               CountActiveEnemies() > 0)
        {
            if (IsGameOver())
            {
                isTimerRunning = false;
                yield break;
            }

            yield return new WaitForSeconds(0.5f);
        }

        isTimerRunning = false;

        // 스테이지 3은 일반 웨이브가 끝났다고 승리하지 않습니다.
        // LOCKBIT 사망 시에만 FinalBossLockbit가 클리어를 처리합니다.
        if (currentStageID == 40002)
        {
            Debug.Log("[WaveManager] 스테이지 3 웨이브 종료. 최종 보스 처치 판정 대기.");
            yield break;
        }

        SaveBestTime();

        if (stageClearUI != null)
            stageClearUI.SetActive(true);

        if (GameManager.instance != null)
            GameManager.instance.TriggerStageClear();
    }

    // ===================================================
    // CSV 경로 번호 변환
    // ===================================================

    private bool TryGetPathIndex(
        WaveData wave,
        out int pathIndex)
    {
        pathIndex = -1;

        // ENM_SPP: 1=A, 2=B, 3=A/B 중 한 곳 랜덤.
        // ENM_SPP가 비어 있으면 기존 Wave_Type을 사용한다.
        int csvPath = wave.ENM_SPP > 0
            ? wave.ENM_SPP
            : wave.Wave_Type;

        if (csvPath == 1)
        {
            pathIndex = 0;
            return true;
        }

        if (csvPath == 2)
        {
            pathIndex = 1;
            return true;
        }

        if (csvPath == 3)
        {
            // 이 CSV 행의 소환 루틴에서 한 번만 선택한다.
            // 같은 행의 Enemy_Count 전체가 선택된 한쪽 경로로 소환된다.
            pathIndex = UnityEngine.Random.Range(0, 2);
            return true;
        }

        Debug.LogError(
            $"[WaveManager] CSV 경로 오류\n" +
            $"Enemy ID: {wave.Enemy_ID}\n" +
            $"ENM_SPP: {wave.ENM_SPP}\n" +
            $"Wave_Type: {wave.Wave_Type}\n" +
            "지원 경로는 1(A), 2(B), 3(A/B 랜덤)입니다."
        );

        return false;
    }

    // ===================================================
    // 몬스터 소환
    // ===================================================

    private IEnumerator SpawnSequenceWrapper(WaveData wave)
    {
        // 중간에 소환 루틴이 종료되어도 개수 관리
        yield return StartCoroutine(SpawnSequence(wave));

        activeSpawnSequences =
            Mathf.Max(0, activeSpawnSequences - 1);
    }

    private IEnumerator SpawnSequence(WaveData wave)
    {
        // MALLOX(스테이지2), LOCKBIT(스테이지3)는 CSV 수량과 무관하게 1회만 생성.
        // 경로는 모든 몬스터와 동일하게 ENM_SPP 1/2/3을 따른다.
        bool isStageBoss =
            (currentStageID == 40001 && wave.Enemy_ID == 20051) ||
            (currentStageID == 40002 && wave.Enemy_ID == 20052);

        if (!TryGetPathIndex(wave, out int pathIndex))
            yield break;

        if (isStageBoss && !spawnedStageBossIDs.Add(wave.Enemy_ID))
        {
            if (showSpawnDebug)
                Debug.Log($"[WaveManager] 보스 {wave.Enemy_ID} 중복 소환 방지", this);
            yield break;
        }

        string sceneName =
            SceneManager.GetActiveScene().name;

        bool isStage2 =
            currentStageID == 40001;

        Waypoints normalWaypoints = null;
        Waypoints_Stage2 stage2Waypoints = null;

        float waitTime = 0f;

        // 현재 스테이지에 맞는 시스템만 탐색
        while (waitTime < 3f)
        {
            if (isStage2)
            {
                stage2Waypoints =
                    Waypoints_Stage2.Instance;

                if (stage2Waypoints == null)
                {
                    stage2Waypoints =
                        FindFirstObjectByType<Waypoints_Stage2>();
                }

                if (stage2Waypoints != null &&
                    stage2Waypoints.isActiveAndEnabled)
                {
                    break;
                }
            }
            else
            {
                normalWaypoints =
                    Waypoints.Instance;

                if (normalWaypoints == null)
                {
                    normalWaypoints =
                        FindFirstObjectByType<Waypoints>();
                }

                if (normalWaypoints != null &&
                    normalWaypoints.isActiveAndEnabled)
                {
                    break;
                }
            }

            waitTime += 0.05f;
            yield return new WaitForSeconds(0.05f);
        }

        if (isStage2 && (stage2Waypoints == null || !stage2Waypoints.isActiveAndEnabled))
        {
            Debug.LogError(
                "[WaveManager] 스테이지 2 웨이포인트 없음"
            );
            yield break;
        }

        if (!isStage2 && (normalWaypoints == null || !normalWaypoints.isActiveAndEnabled))
        {
            Debug.LogError(
                "[WaveManager] 일반 웨이포인트 없음"
            );
            yield break;
        }

        if (showSpawnDebug)
        {
            Debug.Log(
                $"[WaveManager] 소환 시작\n" +
                $"Scene: {sceneName}\n" +
                $"Enemy ID: {wave.Enemy_ID}\n" +
                $"CSV ENM_SPP: {wave.ENM_SPP}\n" +
                $"Path: {(pathIndex == 0 ? "A" : "B")}\n" +
                $"Count: {(isStageBoss ? 1 : wave.Enemy_Count)}" +
                (isStageBoss ? "\n스테이지 보스 1회 소환 (CSV ENM_SPP 적용)" : "")
            );
        }

        int spawnCount = isStageBoss ? 1 : wave.Enemy_Count;
        for (int i = 0; i < spawnCount; i++)
        {
            if (IsGameOver())
                yield break;

            if (isStage2)
            {
                if (stage2Waypoints == null ||
                    !stage2Waypoints.isActiveAndEnabled)
                    yield break;

                stage2Waypoints.SpawnEnemy(
                    wave.Enemy_ID,
                    pathIndex
                );
            }
            else
            {
                if (normalWaypoints == null ||
                    !normalWaypoints.isActiveAndEnabled)
                    yield break;

                normalWaypoints.SpawnEnemy(
                    wave.Enemy_ID,
                    pathIndex
                );
            }

            if (i < spawnCount - 1)
            {
                yield return new WaitForSeconds(
                    Mathf.Max(0f, wave.Spawn_Interval)
                );
            }
        }

        if (SFXManager.Instance != null)
            SFXManager.Instance.PlaySpawnSFX(0);
    }

    // 최종 보스가 승리했을 때 웨이브 기록을 저장합니다.
    public void OnFinalBossDefeated()
    {
        if (currentStageID != 40002) return;
        isTimerRunning = false;
        SaveBestTime();
        Debug.Log("[WaveManager] LOCKBIT 처치: 최고 기록 저장 완료");
    }

    // ===================================================
    // 웨이브 스킵
    // ===================================================

    public void OnClick_SkipIntermission()
    {
        if (isIntermissionActive)
        {
            skipRequested = true;
        }
        else
        {
            battleSkipRequested = true;
        }
    }

    // ===================================================
    // 유틸리티
    // ===================================================

    private bool IsGameOver()
    {
        return GameManager.instance != null &&
               GameManager.instance.isGameOver;
    }

    private int CountActiveEnemies()
    {
        return GameObject.FindGameObjectsWithTag("Enemy").Length;
    }

    private void SaveBestTime()
    {
        string scene =
            SceneManager.GetActiveScene().name;

        string key = $"BestTime_{scene}";

        float savedBest =
            PlayerPrefs.GetFloat(key, float.MaxValue);

        if (ElapsedTime < savedBest)
        {
            PlayerPrefs.SetFloat(key, ElapsedTime);
            PlayerPrefs.Save();
        }
    }

    // ===================================================
    // 웨이브 초기화
    // ===================================================

    public void ResetWaveManager()
    {
        StopAllCoroutines();
        CancelInvoke();

        ElapsedTime = 0f;
        isTimerRunning = false;

        isIntermissionActive = false;
        skipRequested = false;
        battleSkipRequested = false;

        activeSpawnSequences = 0;
        spawnedStageBossIDs.Clear();

        GameObject[] activeEnemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        foreach (GameObject enemy in activeEnemies)
        {
            if (enemy != null)
                Destroy(enemy);
        }

        Debug.Log(
            "[WaveManager] 웨이브 상태 초기화 완료"
        );
    }
}
