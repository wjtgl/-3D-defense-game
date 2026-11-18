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
    [Tooltip(
        "스테이지 테이블 Total_Waves 값. " +
        "0이면 비교를 생략합니다. " +
        "실제 웨이브 행 수를 임의로 잘라내지 않습니다."
    )]
    [Min(0)]
    public int expectedTotalWaves = 0;

    [Header("디버그")]
    public bool showSpawnDebug = true;

    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();

    private bool isIntermissionActive = false;
    private bool skipRequested = false;
    private bool battleSkipRequested = false;

    // 스킵 버튼을 누른 웨이브에서는 다시 표시하지 않습니다.
    private bool skipButtonDismissedThisWave = false;

    private int activeSpawnSequences = 0;
    private int currentStageID = 40000;

    // 스테이지별 보스 중복 소환 방지
    private readonly HashSet<int> spawnedStageBossIDs =
        new HashSet<int>();

    // 실제 카운트다운을 재생한 매니저 참조
    private SFXManager countdownSFXManager;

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
        if (Instance != this)
            return;

        StopCountdownSound();
        Instance = null;
    }

    private void Start()
    {
        StopAllCoroutines();
        CancelInvoke();
        StopCountdownSound();

        isTimerRunning = false;
        activeSpawnSequences = 0;
        spawnedStageBossIDs.Clear();

        isIntermissionActive = false;
        skipRequested = false;
        battleSkipRequested = false;
        skipButtonDismissedThisWave = false;

        if (stageClearUI == null)
            stageClearUI = GameObject.Find("VictoryScreen");

        if (stageClearUI != null)
            stageClearUI.SetActive(false);

        HideWaveSkipButton();

        Time.timeScale = 1f;

        if (hpBarUI == null)
            hpBarUI = FindFirstObjectByType<BaseHPBarUI>();

        if (GameManager.instance != null)
            GameManager.instance.isGameOver = false;

        Invoke(nameof(StartWaveSystem), 0.3f);
    }

    private void Update()
    {
        if (isTimerRunning && !IsGameOver())
            ElapsedTime += Time.deltaTime;
    }

    // 結果画面でもスキップボタンを非表示にする
    private void LateUpdate()
    {
        bool resultScreenActive =
            IsGameOver() ||
            (stageClearUI != null &&
             stageClearUI.activeInHierarchy);

        if (skipButtonDismissedThisWave || resultScreenActive)
            HideWaveSkipButton();

        if (resultScreenActive)
            StopCountdownSound();
    }

    private void HideWaveSkipButton()
    {
        if (waveSkipButtonObject != null &&
            waveSkipButtonObject.activeSelf)
        {
            waveSkipButtonObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        HideWaveSkipButton();
        StopCountdownSound();
    }

    // ===================================================
    // 사운드
    // ===================================================

    private void PlayCountdownSound(float remainingSeconds)
    {
        countdownSFXManager = SFXManager.Instance;

        if (countdownSFXManager == null)
        {
            Debug.LogWarning(
                "[WaveManager] 카운트다운을 재생할 " +
                "SFXManager가 없습니다.",
                this
            );
            return;
        }

        countdownSFXManager.PlayWaveCountdownSFX(
            remainingSeconds
        );
    }

    private void StopCountdownSound()
    {
        if (countdownSFXManager != null)
            countdownSFXManager.StopWaveCountdownSFX();

        countdownSFXManager = null;
    }

    private void PlayBossMusicForWave(
        int waveNumber,
        List<WaveData> subSpawns)
    {
        bool stage2BossWave =
            currentStageID == 40001 &&
            waveNumber == 9 &&
            subSpawns.Exists(
                x => x.Enemy_ID == 20051 &&
                     x.Enemy_Count > 0
            );

        bool stage3BossWave =
            currentStageID == 40002 &&
            waveNumber == 12 &&
            subSpawns.Exists(
                x => x.Enemy_ID == 20052 &&
                     x.Enemy_Count > 0
            );

        if (!stage2BossWave && !stage3BossWave)
            return;

        if (BGMManager.Instance == null)
        {
            Debug.LogWarning(
                "[WaveManager] 보스 BGM을 재생할 " +
                "BGMManager가 없습니다.",
                this
            );
            return;
        }

        BGMManager.Instance.PlayBossBGM(currentStageID);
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
        if (Stage1TutorialController.ShouldWaitForTutorial(gameObject.scene))
        {
            Invoke(nameof(StartWaveSystem), 0.1f);
            return;
        }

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

        // 수량이 불일치해도 마지막 보스가 누락되지 않도록
        // CSV 웨이브를 강제로 잘라내지 않습니다.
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
    // CSV 데이터 검증
    // ===================================================

    private void ValidateLoadedWaveData()
    {
        if (expectedTotalWaves > 0 &&
            uniqueWaveIDs.Count != expectedTotalWaves)
        {
            Debug.LogWarning(
                "[WaveManager] 스테이지 테이블과 " +
                "웨이브 CSV의 수량이 다릅니다.\n" +
                $"Stage ID: {currentStageID}\n" +
                $"Total_Waves(Inspector): {expectedTotalWaves}\n" +
                $"웨이브 CSV 고유 ID 개수: {uniqueWaveIDs.Count}\n" +
                "데이터를 확인하세요. " +
                "현재는 CSV의 모든 웨이브를 진행합니다.",
                this
            );
        }

        int bossID =
            currentStageID == 40001 ? 20051 :
            currentStageID == 40002 ? 20052 : -1;

        bool bossRowFound = false;
        int randomPathRows = 0;

        foreach (WaveData row in myStageWaves)
        {
            int csvPath = row.ENM_SPP > 0
                ? row.ENM_SPP
                : row.Wave_Type;

            if (csvPath == 3)
                randomPathRows++;

            if (csvPath < 1 || csvPath > 3)
            {
                Debug.LogError(
                    "[WaveManager] CSV 경로 값 오류: " +
                    $"Stage={row.Stage_ID}, " +
                    $"Wave={row.ID}, " +
                    $"Enemy={row.Enemy_ID}, " +
                    $"ENM_SPP={row.ENM_SPP}, " +
                    $"Wave_Type={row.Wave_Type}. " +
                    "경로는 1(A), 2(B), 3(랜덤)만 지원합니다.",
                    this
                );
            }

            if (row.Enemy_ID == bossID &&
                row.Enemy_Count > 0)
            {
                bossRowFound = true;
            }
        }

        if (bossID != -1 && !bossRowFound)
        {
            Debug.LogWarning(
                $"[WaveManager] 스테이지 {currentStageID}에서 " +
                $"보스 {bossID}의 소환 CSV 행을 찾지 못했습니다.",
                this
            );
        }

        if (showSpawnDebug)
        {
            string bossStatus = bossID == -1
                ? "해당 없음"
                : bossRowFound.ToString();

            Debug.Log(
                $"[WaveManager] CSV 검증: Stage={currentStageID}, " +
                $"고유 웨이브={uniqueWaveIDs.Count}, " +
                $"랜덤(A/B) 소환 행={randomPathRows}, " +
                $"보스 행 존재={bossStatus}",
                this
            );
        }
    }

    // ===================================================
    // 웨이브 준비
    // ===================================================

    private IEnumerator ReadyAndStartWaveLoop()
    {
        // 첫 웨이브 준비 시간은 기존대로 유지합니다.
        // 이 구간에서는 5초 카운트다운 음원을 재생하지 않습니다.
        float prepTimer = 2.5f;

        while (prepTimer > 0f)
        {
            if (IsGameOver())
            {
                StopCountdownSound();
                isTimerRunning = false;
                yield break;
            }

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
                StopCountdownSound();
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
            skipButtonDismissedThisWave = false;
            activeSpawnSequences = 0;

            HideWaveSkipButton();
            StopCountdownSound();

            // Stage 2: 9웨이브 / Stage 3: 12웨이브
            PlayBossMusicForWave(w + 1, subSpawns);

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

            // 팀원 기능 유지:
            // LOCKBIT 실제 생성과 초기화 이후
            // FinalBossLockbit의 제한시간을 UI에 표시합니다.
            bool stage3FinalBossWave =
                currentStageID == 40002 &&
                subSpawns.Exists(
                    x => x.Enemy_ID == 20052 &&
                         x.Enemy_Count > 0
                );

            if (stage3FinalBossWave)
            {
                FinalBossLockbit lockbit = null;
                float spawnFailureWait = 0f;

                while (!IsGameOver())
                {
                    lockbit =
                        FindFirstObjectByType<FinalBossLockbit>();

                    if (lockbit != null &&
                        lockbit.BattleStarted)
                    {
                        break;
                    }

                    if (activeSpawnSequences == 0)
                    {
                        spawnFailureWait += Time.deltaTime;

                        if (spawnFailureWait > 10f)
                        {
                            Debug.LogError(
                                "[WaveManager] Stage 3 LOCKBIT " +
                                "생성/초기화 실패: " +
                                "보스가 10초 동안 준비되지 않았습니다.",
                                this
                            );

                            StopCountdownSound();
                            isTimerRunning = false;

                            if (GameManager.instance != null &&
                                !IsGameOver())
                            {
                                GameManager.instance.TriggerGameOver();
                            }

                            yield break;
                        }
                    }

                    yield return null;
                }

                if (IsGameOver())
                {
                    StopCountdownSound();
                    isTimerRunning = false;
                    yield break;
                }

                if (showSpawnDebug)
                {
                    Debug.Log(
                        "[WaveManager] Stage 3 LOCKBIT " +
                        "실제 소환 확인, 보스 제한시간 " +
                        $"{lockbit.RemainingBossTime:F1}초 시작",
                        this
                    );
                }

                // 시간 차감과 승패는 FinalBossLockbit가 담당
                float missingBossTimer = 0f;

                while (!IsGameOver())
                {
                    if (lockbit == null)
                    {
                        missingBossTimer += Time.deltaTime;

                        if (missingBossTimer > 2f)
                        {
                            Debug.LogError(
                                "[WaveManager] LOCKBIT이 " +
                                "결과 처리 전에 씬에서 사라졌습니다.",
                                this
                            );

                            StopCountdownSound();
                            isTimerRunning = false;

                            if (GameManager.instance != null &&
                                !IsGameOver())
                            {
                                GameManager.instance.TriggerGameOver();
                            }

                            yield break;
                        }
                    }
                    else
                    {
                        missingBossTimer = 0f;

                        if (hpBarUI != null)
                        {
                            hpBarUI.SetTimer(
                                lockbit.RemainingBossTime
                            );
                        }
                    }

                    yield return null;
                }

                StopCountdownSound();
                isTimerRunning = false;

                if (hpBarUI != null)
                    hpBarUI.SetTimer(0f);

                yield break;
            }

            float battleTimer = subSpawns[0].Wave_Time;

            if (hpBarUI != null)
                hpBarUI.SetTimer(battleTimer);

            // 일반 웨이브 전투 시간
            while (battleTimer > 0f)
            {
                if (IsGameOver())
                {
                    StopCountdownSound();
                    isTimerRunning = false;
                    yield break;
                }

                if (battleSkipRequested)
                    break;

                bool isLastWave =
                    w >= uniqueWaveIDs.Count - 1;

                // 소환이 완료되고 필드에 적이 없어야 조기 종료
                if (activeSpawnSequences == 0 &&
                    CountActiveEnemies() == 0)
                {
                    break;
                }

                if (!isLastWave &&
                    !skipButtonDismissedThisWave &&
                    !battleSkipRequested &&
                    !IsGameOver() &&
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

            HideWaveSkipButton();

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
            bool countdownStarted = false;

            while (intermissionTimer > 0f)
            {
                if (IsGameOver())
                {
                    StopCountdownSound();
                    isIntermissionActive = false;
                    isTimerRunning = false;
                    yield break;
                }

                if (skipRequested)
                    break;

                if (hpBarUI != null)
                    hpBarUI.SetTimer(intermissionTimer);

                // 마지막 5초에 전체 음원을 한 번만 재생
                if (!countdownStarted &&
                    intermissionTimer <= 5f &&
                    Time.timeScale > 0f)
                {
                    countdownStarted = true;
                    PlayCountdownSound(intermissionTimer);
                }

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

            StopCountdownSound();

            if (hpBarUI != null)
            {
                hpBarUI.SetTimer(0f);
                hpBarUI.PlayTimerPunch();
            }

            yield return new WaitForSeconds(0.3f);

            isIntermissionActive = false;
        }

        // 모든 소환과 실제 생존한 몬스터 처리가 끝날 때까지 대기
        float nextClearDiagnostic = Time.realtimeSinceStartup + 5f;
        while (activeSpawnSequences > 0 ||
               CountActiveEnemies() > 0)
        {
            if (IsGameOver())
            {
                StopCountdownSound();
                isTimerRunning = false;
                yield break;
            }

            if (showSpawnDebug && Time.realtimeSinceStartup >= nextClearDiagnostic)
            {
                LogClearWaitState();
                nextClearDiagnostic = Time.realtimeSinceStartup + 5f;
            }
            yield return new WaitForSeconds(0.5f);
        }

        StopCountdownSound();
        isTimerRunning = false;

        // Stage 3 클리어는 LOCKBIT 사망 시에만 처리
        if (currentStageID == 40002)
        {
            Debug.Log(
                "[WaveManager] 스테이지 3 웨이브 종료. " +
                "최종 보스 처치 판정 대기."
            );
            yield break;
        }

        SaveBestTime();
        HideWaveSkipButton();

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
        if (currentStageID == 40001 && wave.Enemy_ID == 20051)
        {
            pathIndex = 0;
            if (showSpawnDebug) Debug.Log("[WaveManager] Stage 2 MALLOX: A 고정 (CSV 1 / pathIndex 0)", this);
            return true;
        }

        // Stage 3의 보스만 B로 고정합니다. CSV 2 = 코드 인덱스 1.
        // 일반 몬스터와 Stage 2 보스는 아래의 기존 CSV 변환을 사용합니다.
        if (currentStageID == 40002 &&
            (wave.Enemy_ID == 20051 || wave.Enemy_ID == 20052))
        {
            pathIndex = 1;
            if (showSpawnDebug)
                Debug.Log($"[WaveManager] Stage 3 보스 {wave.Enemy_ID}: B 고정 (CSV 2 / pathIndex 1)", this);
            return true;
        }

        // ENM_SPP: 1=A, 2=B, 3=A/B 랜덤
        // 값이 없으면 기존 Wave_Type 사용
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
            // 같은 CSV 행의 적들은 선택된 한쪽 경로로 소환
            pathIndex = UnityEngine.Random.Range(0, 2);
            return true;
        }

        Debug.LogError(
            "[WaveManager] CSV 경로 오류\n" +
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
        yield return StartCoroutine(SpawnSequence(wave));

        activeSpawnSequences =
            Mathf.Max(0, activeSpawnSequences - 1);
    }

    private IEnumerator SpawnSequence(WaveData wave)
    {
        // Stage 2 MALLOX와 Stage 3 LOCKBIT은 1회 소환
        // Stage 3 보스는 B 고정, 나머지 경로는 CSV의 ENM_SPP 값을 따릅니다.
        bool isStageBoss =
            (currentStageID == 40001 &&
             wave.Enemy_ID == 20051) ||
            (currentStageID == 40002 &&
             wave.Enemy_ID == 20052);

        if (!TryGetPathIndex(wave, out int pathIndex))
            yield break;

        if (isStageBoss &&
            !spawnedStageBossIDs.Add(wave.Enemy_ID))
        {
            if (showSpawnDebug)
            {
                Debug.Log(
                    $"[WaveManager] 보스 {wave.Enemy_ID} " +
                    "중복 소환 방지",
                    this
                );
            }

            yield break;
        }

        string sceneName =
            SceneManager.GetActiveScene().name;

        bool isStage2 =
            currentStageID == 40001;

        Waypoints normalWaypoints = null;
        Waypoints_Stage2 stage2Waypoints = null;

        float waitTime = 0f;

        while (waitTime < 3f)
        {
            if (IsGameOver())
                yield break;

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

        if (isStage2 &&
            (stage2Waypoints == null ||
             !stage2Waypoints.isActiveAndEnabled))
        {
            Debug.LogError(
                "[WaveManager] 스테이지 2 웨이포인트 없음"
            );
            yield break;
        }

        if (!isStage2 &&
            (normalWaypoints == null ||
             !normalWaypoints.isActiveAndEnabled))
        {
            Debug.LogError(
                "[WaveManager] 일반 웨이포인트 없음"
            );
            yield break;
        }

        if (showSpawnDebug)
        {
            Debug.Log(
                "[WaveManager] 소환 시작\n" +
                $"Scene: {sceneName}\n" +
                $"Enemy ID: {wave.Enemy_ID}\n" +
                $"CSV ENM_SPP: {wave.ENM_SPP}\n" +
                $"Path: {(pathIndex == 0 ? "A" : "B")}\n" +
                $"Count: {(isStageBoss ? 1 : wave.Enemy_Count)}" +
                (isStageBoss
                    ? (currentStageID == 40002
                        ? "\n스테이지 보스 1회 소환 (B 고정)"
                        : "\n스테이지 보스 1회 소환 (CSV ENM_SPP 적용)")
                    : "")
            );
        }

        int spawnCount =
            isStageBoss ? 1 : wave.Enemy_Count;

        for (int i = 0; i < spawnCount; i++)
        {
            if (IsGameOver())
                yield break;

            if (isStage2)
            {
                if (stage2Waypoints == null ||
                    !stage2Waypoints.isActiveAndEnabled)
                {
                    yield break;
                }

                stage2Waypoints.SpawnEnemy(
                    wave.Enemy_ID,
                    pathIndex
                );
            }
            else
            {
                if (normalWaypoints == null ||
                    !normalWaypoints.isActiveAndEnabled)
                {
                    yield break;
                }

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

    public void OnFinalBossDefeated()
    {
        if (currentStageID != 40002)
            return;

        StopCountdownSound();
        isTimerRunning = false;

        HideWaveSkipButton();
        SaveBestTime();

        Debug.Log(
            "[WaveManager] LOCKBIT 처치: 최고 기록 저장 완료"
        );
    }

    // ===================================================
    // 웨이브 스킵
    // ===================================================

    public void OnClick_SkipIntermission()
    {
        // 클릭 즉시 숨기고 같은 웨이브에서 재표시하지 않음
        skipButtonDismissedThisWave = true;
        HideWaveSkipButton();

        // 결과 화면에서는 게임 진행을 변경하지 않음
        if (IsGameOver())
            return;

        if (isIntermissionActive)
        {
            skipRequested = true;
            StopCountdownSound();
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

    private bool IsLivingStageEnemy(Enemy enemy)
    {
        // 태그가 붙은 이펙트, 사망 연출, 다른 씬의 오브젝트는 전투 중인 적이 아닙니다.
        return enemy != null && enemy.gameObject.scene == gameObject.scene &&
               enemy.gameObject.activeInHierarchy && !enemy.IsDeadCheck() && enemy.health > 0f;
    }

    private int CountActiveEnemies()
    {
        int count = 0;
        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            if (IsLivingStageEnemy(enemy)) count++;
        return count;
    }

    private void LogClearWaitState()
    {
        var living = new List<string>();
        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            if (IsLivingStageEnemy(enemy))
                living.Add($"{enemy.name} (ID={enemy.enemyID}, HP={enemy.health:F1}, 위치={enemy.transform.position})");
        Debug.LogWarning(
            $"[WaveManager] 마지막 웨이브 클리어 대기: 소환 작업={activeSpawnSequences}, 생존 적={living.Count}\n" +
            string.Join("\n", living), this);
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
        StopCountdownSound();

        ElapsedTime = 0f;
        isTimerRunning = false;

        isIntermissionActive = false;
        skipRequested = false;
        battleSkipRequested = false;
        skipButtonDismissedThisWave = false;

        HideWaveSkipButton();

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