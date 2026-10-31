using UnityEngine;
using UnityEngine.SceneManagement;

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
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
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
        gameOverUI = GameObject.Find("DefeatScreen");
        stageClearUI = GameObject.Find("VictoryScreen");

        if (gameOverUI == null || stageClearUI == null)
        {
            Transform[] allObjects = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (Transform t in allObjects)
            {
                if (t.gameObject.scene.name == null) continue;

                if (gameOverUI == null && t.name == "DefeatScreen")
                {
                    gameOverUI = t.gameObject;
                }
                else if (stageClearUI == null && t.name == "VictoryScreen")
                {
                    stageClearUI = t.gameObject;
                }

                if (gameOverUI != null && stageClearUI != null) break;
            }
        }
    }

    public void InitializeStageDirect(string loadedSceneName)
    {
        Time.timeScale = 1f;
        isGameOver = false;

        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);

        // ★ [씬 이름 정밀 분기]: Stage 3, Stage 2, Stage 1 명확한 ID 부여
        if (loadedSceneName.Equals("Stage 3") || loadedSceneName.Contains("Stage3") || loadedSceneName.Contains("Stage 3"))
            currentStageID = 40002;
        else if (loadedSceneName.Equals("Stage 2") || loadedSceneName.Contains("Stage2") || loadedSceneName.Contains("Stage 2"))
            currentStageID = 40001;
        else
            currentStageID = 40000;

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

                Debug.Log($"<color=lime><b>[GameManager]</b></color> 스테이지 로드 완료! ID: {currentStageID} | HP: {currentBaseHP} | 총 웨이브: {totalWaves}");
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