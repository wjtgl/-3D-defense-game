using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;

// 정의 : 게임의 핵심 라이프 상태, 스테이지 전역 변수 동기화 및 다시하기/씬 이동 시 데이터 리셋 마스터 핸들러
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("현재 스테이지 설정")]
    public int currentStageID = 40000;

    [Header("중앙 기지 체력 상태")]
    public int currentBaseHP;
    public int maxBaseHP;
    public bool isGameOver = false;

    [Header("실시간 웨이브 동기화")]
    public int currentWaveIndex = 0;
    public int totalWaves = 0;

    [Header("현재 진행 중인 진짜 엑셀 웨이브 고유 ID")]
    public int currentWaveID = 0;

    [Header("게임 결과 UI 팝업 패널")]
    public GameObject gameOverUI;     // DefeatScreen
    public GameObject stageClearUI;   // VictoryScreen

    [Header("중앙 타워 피격 이펙트")]
    public GameObject baseDamageEffect;   // 피격 이펙트 프리팹
    public Transform baseTowerTransform;  // 중앙 타워 오브젝트 연결

    void Awake()
    {
        // ★ 싱글톤 중복 생성 방지 강화
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Stage 씬 진입 시 전역 상태 완전 초기화
        if (scene.name.StartsWith("Stage") || scene.name.Contains("Stage"))
        {
            isGameOver = false;
            Time.timeScale = 1f;

            // 1. 이전 씬 결과 UI 참조 초기화 후 새 씬 UI 바인딩
            gameOverUI = null;
            stageClearUI = null;
            FindResultScreensSecure();

            // 2. 스테이지 데이터 및 ID 정밀 동기화
            InitializeStageDirect(scene.name);
        }
    }

    void FindResultScreensSecure()
    {
        // 씬 내에서 활성/비활성 상태와 상관없이 결과 UI 컴포넌트 안전하게 탐색
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            Transform[] transforms = canvas.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in transforms)
            {
                if (gameOverUI == null && t.name == "DefeatScreen")
                {
                    gameOverUI = t.gameObject;
                }
                else if (stageClearUI == null && t.name == "VictoryScreen")
                {
                    stageClearUI = t.gameObject;
                }
            }
        }

        // 만약 못 찾았을 경우 대비한 백업 로직
        if (gameOverUI == null)
        {
            GameObject go = GameObject.Find("DefeatScreen");
            if (go != null) gameOverUI = go;
        }
        if (stageClearUI == null)
        {
            GameObject go = GameObject.Find("VictoryScreen");
            if (go != null) stageClearUI = go;
        }
    }

    public void InitializeStageDirect(string loadedSceneName)
    {
        Time.timeScale = 1f;
        isGameOver = false;

        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);

        // ★ [스마트 스테이지 번호 추출]: 씬 이름에 포함된 숫자(예: "Stage 3" -> 3)를 정규식으로 자동 추출
        int stageNumber = 1;
        Match match = Regex.Match(loadedSceneName, @"\d+");
        if (match.Success)
        {
            int.TryParse(match.Value, out stageNumber);
        }

        // 스테이지 번호에 맞춰 ID 동적 매핑 (1->40000, 2->40001, 3->40002 등)
        currentStageID = 40000 + Mathf.Max(0, stageNumber - 1);

        if (DataManager.instance != null && DataManager.instance.stageTable != null)
        {
            StageData stageData = DataManager.instance.stageTable.Find(x => x.ID == currentStageID);
            if (stageData != null)
            {
                maxBaseHP = stageData.Start_HP;
                totalWaves = stageData.Total_Waves;
                currentBaseHP = maxBaseHP;
                currentWaveIndex = 0;
                currentWaveID = 0;

                Debug.Log($"<color=lime><b>[GameManager]</b></color> 스테이지 로드 완료! 씬: {loadedSceneName} | ID: {currentStageID} | HP: {currentBaseHP} | 총 웨이브: {totalWaves}");
            }
            else
            {
                SetDefaultStageData();
            }
        }
        else
        {
            SetDefaultStageData();
        }

        if (MoneyManager.instance != null) MoneyManager.instance.ResetMoney();
    }

    void SetDefaultStageData()
    {
        maxBaseHP = 100;
        currentBaseHP = 100;
        totalWaves = 6;
        currentWaveIndex = 0;
        currentWaveID = 0;
        Debug.LogWarning($"<color=orange><b>[GameManager 경고]</b></color> 엑셀 StageTable을 찾지 못해 기본값으로 세팅됩니다. StageID: {currentStageID}");
    }

    public void ResetGameManager()
    {
        isGameOver = false;
        currentWaveIndex = 0;
        currentWaveID = 0;
    }

    public void TakeBaseDamage(int damage)
    {
        if (isGameOver) return;
        currentBaseHP = Mathf.Max(0, currentBaseHP - damage);

        if (baseDamageEffect != null && baseTowerTransform != null)
        {
            GameObject effect = Instantiate(baseDamageEffect, baseTowerTransform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        SFXManager.Instance?.PlayBaseDamageSFX();

        if (currentBaseHP <= 0) TriggerGameOver();
    }

    void TriggerGameOver()
    {
        isGameOver = true;
        Time.timeScale = 0f;

        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
        }
        else
        {
            FindResultScreensSecure();
            if (gameOverUI != null) gameOverUI.SetActive(true);
        }

        BGMManager.Instance?.PlayDefeatBGM();
    }

    public void TriggerStageClear()
    {
        Time.timeScale = 0f;

        if (stageClearUI != null)
        {
            stageClearUI.SetActive(true);
        }
        else
        {
            FindResultScreensSecure();
            if (stageClearUI != null) stageClearUI.SetActive(true);
        }

        BGMManager.Instance?.PlayVictoryBGM();
    }
}