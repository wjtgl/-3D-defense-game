using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : 웨이브 흐름, 타이머, 인터미션, 스킵 버튼, 그리고 다시하기 데이터 소독을 총괄하는 최종 스폰 매니저
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("UI 제어")]
    public GameObject stageClearUI; // 기획 사양: 하이러키의 VictoryScreen 오브젝트와 연동됩니다.
    public GameObject waveSkipButtonObject;

    [Header("HP바 UI 연결")]
    public BaseHPBarUI hpBarUI;

    // 내부 상태 변수 세트
    private List<int> uniqueWaveIDs = new List<int>();
    private List<WaveData> myStageWaves = new List<WaveData>();
    private bool isIntermissionActive = false;
    private bool skipRequested = false;
    private bool battleSkipRequested = false;

    // 경과 시간 (결과 화면 및 최고 기록 갱신용)
    public float ElapsedTime { get; private set; } = 0f;
    private bool isTimerRunning = false;

    void Awake()
    {
        // 씬이 리로드(다시하기)될 때마다 새로운 하이러키 인스턴스로 바인딩 정산 원복
        Instance = this;
    }

    void Start()
    {
        // [주소 유실 완전 방치선]: 다시하기 리로드 시 이전 판의 파괴된 유령 주소를 버리고, 
        // 이번 새 판에서 태어난 진짜 승리 UI("VictoryScreen")를 실시간 이름 검색으로 바인딩합니다.
        if (stageClearUI == null)
        {
            stageClearUI = GameObject.Find("VictoryScreen");
        }

        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (waveSkipButtonObject != null) waveSkipButtonObject.SetActive(false);

        Time.timeScale = 1f;

        if (hpBarUI == null) hpBarUI = FindFirstObjectByType<BaseHPBarUI>();

        // GameManager의 스테이지 테이블 초기화 연산 마진을 벌기 위해 0.25초 뒤 안전 기동
        Invoke("StartWaveSystem", 0.25f);
    }

    void Update()
    {
        // 실시간 클리어 시간 정산 누적 타이머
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
        int stageID = GameManager.instance.currentStageID;

        // 만약 GameManager의 ID가 0이거나 잘못되었다면 씬 이름으로 재확정
        if (stageID <= 0)
        {
            stageID = (sceneName.Contains("Stage 2") || sceneName.Contains("Stage 2")) ? 40001
                    : (sceneName.Contains("Stage 3") || sceneName.Contains("Stage 3")) ? 40002
                    : 40000;
            GameManager.instance.currentStageID = stageID;
        }

        // 엑셀 웨이브 테이블 통신 로드
        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == stageID);

        // 데이터가 안 찾아질 경우의 방어선 (만약 엑셀 ID가 다를 경우를 대비해 스테이지 1 데이터 등으로 폴백 방지 또는 로그 출력)
        if (myStageWaves == null || myStageWaves.Count == 0)
        {
            Debug.LogError($"<color=red><b>[WaveManager]</b></color> 스테이지 ID ({stageID})에 해당하는 웨이브 데이터가 없습니다! 엑셀의 Stage_ID를 확인하세요.");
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

        if (uniqueWaveIDs.Count > 0)
            StartCoroutine(WaveMasterLoop());
    }

    IEnumerator WaveMasterLoop()
    {
        // 첫 스폰 전 1초의 시각적 안정 마진 확보
        yield return new WaitForSeconds(1f);

        for (int w = 0; w < uniqueWaveIDs.Count; w++)
        {
            if (GameManager.instance.isGameOver) yield break;

            int currentWaveID = uniqueWaveIDs[w];
            GameManager.instance.currentWaveIndex = w + 1;
            GameManager.instance.currentWaveID = currentWaveID;

            List<WaveData> subSpawns = myStageWaves.FindAll(x => x.ID == currentWaveID);

            // ── 1단계: 적 스폰 전송 (하단에 완치된 SpawnSequence로 병렬 구동) ──
            foreach (var spawn in subSpawns)
            {
                if (spawn.Enemy_Count > 0)
                    StartCoroutine(SpawnSequence(spawn));
            }

            // ── 2단계: 인게임 전투 타이머 카운트다운 ──
            battleSkipRequested = false;
            float battleTimer = subSpawns[0].Wave_Time;
            if (hpBarUI != null) hpBarUI.SetTimer(battleTimer);

            // 전투 타이머 while 루프 안에서
            while (battleTimer > 0f)
            {
                if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
                if (battleSkipRequested) break;

                bool isLastWave = (w >= uniqueWaveIDs.Count - 1);

                // 모든 웨이브에서 적 전멸 시 즉시 다음 단계로 (마지막 웨이브 포함)
                if (GameObject.FindGameObjectsWithTag("Enemy").Length == 0)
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

            // ── 3단계: 인터미션(웨이브 대기 시간) 카운트다운 ──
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
                    if (hpBarUI != null) hpBarUI.PlayTimerPunch(); // 째깍째깍 사운드/비주얼 펀치 연출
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

        // ── 4단계: 마지막 라운드 스폰 종료 후, 필드에 남아있는 최종 몬스터 사냥 완료까지 실시간 대기 ──
        while (GameObject.FindGameObjectsWithTag("Enemy").Length > 0)
        {
            if (GameManager.instance.isGameOver) { isTimerRunning = false; yield break; }
            yield return new WaitForSeconds(0.5f);
        }

        // 모든 적 처단 완료 ➡️ 타이머 정지
        isTimerRunning = false;

        // 최고 클리어 단축 기록 계산 및 PlayerPrefs 영구 로컬 저장 데이터 베이스 동기화
        string scene = SceneManager.GetActiveScene().name;
        string key = $"BestTime_{scene}";
        float savedBest = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (ElapsedTime < savedBest)
        {
            PlayerPrefs.SetFloat(key, ElapsedTime);
            PlayerPrefs.Save();
        }

        // [승리 UI 및 게임매니저 클리어 트리거 연동 작동]
        if (stageClearUI != null) stageClearUI.SetActive(true);
        GameManager.instance.TriggerStageClear();
    }

    public void OnClick_SkipIntermission()
    {
        if (isIntermissionActive) skipRequested = true;
        else battleSkipRequested = true;
    }

    /// <summary>
    /// ★ [초정밀 보정 격발 엔진]: 스테이지 1, 2, 3 웨이포인트 주소 유실 및 널 에러 완전 방어선
    /// </summary>
    IEnumerator SpawnSequence(WaveData wave)
    {
        // GameManager의 스테이지 ID를 최우선 기준으로 삼고, 보조로 씬 이름 검사
        int stageID = (GameManager.instance != null) ? GameManager.instance.currentStageID : 40000;
        string sceneName = SceneManager.GetActiveScene().name;

        bool isStage2 = (stageID == 40001) || sceneName.Contains("Stage 2") || sceneName.Contains("Stage2");

        // ── 1. 스테이지별 웨이포인트 시스템 안전 서치 및 폴백 바인딩 ──
        if (isStage2)
        {
            while (Waypoints_Stage2.Instance == null)
            {
                yield return new WaitForSeconds(0.05f);
            }
        }
        else
        {
            // 스테이지 1 및 스테이지 3 공통 (Waypoints 싱글톤 대기 및 자동 복구)
            while (Waypoints.Instance == null && FindFirstObjectByType<Waypoints>() == null)
            {
                yield return new WaitForSeconds(0.05f);
            }

            if (Waypoints.Instance == null)
            {
                Waypoints wpFallback = FindFirstObjectByType<Waypoints>();
                if (wpFallback != null)
                {
                    wpFallback.ForceResetInstance();
                    yield return null;
                }
            }

            if (Waypoints.Instance == null)
            {
                Debug.LogError("<color=red><b>[WaveManager 치명적 에러]</b></color> Waypoints 시스템을 최종 서치하는 데 실패하여 강제 이탈합니다.");
                yield break;
            }
        }

        int pathIndex = wave.ENM_SPP > 0 ? wave.ENM_SPP - 1 : wave.Wave_Type - 1;

        // ── 2. 스테이지별 실제 스폰 함수 격발 (스테이지 2와 1/3로 깔끔하게 통합) ──
        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance != null && GameManager.instance.isGameOver) yield break;

            if (isStage2)
            {
                if (Waypoints_Stage2.Instance != null)
                    Waypoints_Stage2.Instance.SpawnEnemy(wave.Enemy_ID, pathIndex);
            }
            else
            {
                if (Waypoints.Instance != null)
                    Waypoints.Instance.SpawnEnemy(wave.Enemy_ID, pathIndex);
            }

            if (i < wave.Enemy_Count - 1)
                yield return new WaitForSeconds(wave.Spawn_Interval);
        }

        SFXManager.Instance?.PlaySpawnSFX(0);
    }

    /// <summary>
    /// ★ [다시하기 버그 격파 전용 마스터 소독 함수]
    /// UI단에서 다시하기(Redo) 버튼을 누를 때 호출되어 주행 변수와 가비지 유닛들을 강제 포맷 청소합니다.
    /// </summary>
    public void ResetWaveManager()
    {
        ElapsedTime = 0f;
        isTimerRunning = false;
        isIntermissionActive = false;
        skipRequested = false;
        battleSkipRequested = false;

        // 필드에 살아있던 전 판의 잔여 복제 웜들의 컬렉션 주소 완전 파괴
        GameObject[] activeEnemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in activeEnemies)
        {
            if (enemy != null) Destroy(enemy);
        }

        Debug.Log("<color=cyan><b>[WaveManager 초기화 완료]</b></color> 이전 판 데이터 완전 소독 완료.");
    }
}