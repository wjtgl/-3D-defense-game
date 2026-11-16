using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;

// 게임 전역 상태 및 승리/패배 화면 관리. 스테이지 3 보스전에서도 사용합니다.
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

    [Header("현재 진행 중인 CSV 웨이브 ID")]
    public int currentWaveID = 0;

    [Header("게임 결과 UI")]
    public GameObject gameOverUI;
    public GameObject stageClearUI;

    [Header("중앙 타워 피격 이펙트")]
    public GameObject baseDamageEffect;
    public Transform baseTowerTransform;

    // 승리와 패배가 동시에 실행되지 않도록 차단
    private bool resultDetermined = false;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.StartsWith("Stage") || scene.name.Contains("Stage"))
        {
            isGameOver = false;
            resultDetermined = false;
            Time.timeScale = 1f;

            gameOverUI = null;
            stageClearUI = null;
            FindResultScreensSecure();
            InitializeStageDirect(scene.name);
        }
    }

    private void FindResultScreensSecure()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            Transform[] children = canvas.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (gameOverUI == null && t.name == "DefeatScreen")
                    gameOverUI = t.gameObject;
                else if (stageClearUI == null && t.name == "VictoryScreen")
                    stageClearUI = t.gameObject;
            }
        }

        if (gameOverUI == null)
            gameOverUI = GameObject.Find("DefeatScreen");
        if (stageClearUI == null)
            stageClearUI = GameObject.Find("VictoryScreen");
    }

    public void InitializeStageDirect(string loadedSceneName)
    {
        Time.timeScale = 1f;
        isGameOver = false;
        resultDetermined = false;

        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);

        int stageNumber = 1;
        Match match = Regex.Match(loadedSceneName, @"\d+");
        if (match.Success)
            int.TryParse(match.Value, out stageNumber);

        currentStageID = 40000 + Mathf.Max(0, stageNumber - 1);

        if (DataManager.instance != null && DataManager.instance.stageTable != null)
        {
            StageData data = DataManager.instance.stageTable.Find(x => x.ID == currentStageID);
            if (data != null)
            {
                maxBaseHP = data.Start_HP;
                currentBaseHP = maxBaseHP;
                totalWaves = data.Total_Waves;
                currentWaveIndex = 0;
                currentWaveID = 0;
                Debug.Log($"[GameManager] 스테이지 로드: {loadedSceneName}, ID={currentStageID}, 기지 HP={currentBaseHP}");
            }
            else
                SetDefaultStageData();
        }
        else
            SetDefaultStageData();

        if (MoneyManager.instance != null)
            MoneyManager.instance.ResetMoney();
    }

    private void SetDefaultStageData()
    {
        maxBaseHP = 100;
        currentBaseHP = 100;
        totalWaves = 6;
        currentWaveIndex = 0;
        currentWaveID = 0;
        Debug.LogWarning($"[GameManager] CSV StageTable 없음: 기본값 적용, ID={currentStageID}");
    }

    public void ResetGameManager()
    {
        isGameOver = false;
        resultDetermined = false;
        currentWaveIndex = 0;
        currentWaveID = 0;
    }

    public void TakeBaseDamage(int damage)
    {
        if (isGameOver || resultDetermined) return;
        currentBaseHP = Mathf.Max(0, currentBaseHP - damage);

        if (baseDamageEffect != null && baseTowerTransform != null)
        {
            GameObject effect = Instantiate(baseDamageEffect, baseTowerTransform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        SFXManager.Instance?.PlayBaseDamageSFX();
        if (currentBaseHP <= 0) TriggerGameOver();
    }

    // 보스 제한시간 종료 시 외부에서 호출할 수 있도록 public
    public void TriggerGameOver()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true;
        Time.timeScale = 0f;

        if (gameOverUI == null) FindResultScreensSecure();
        if (gameOverUI != null) gameOverUI.SetActive(true);
        else Debug.LogError("[GameManager] DefeatScreen을 찾을 수 없습니다.");

        BGMManager.Instance?.PlayDefeatBGM();
    }

    public void TriggerStageClear()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true; // 웨이브 진행/추가 공격 차단
        Time.timeScale = 0f;

        if (stageClearUI == null) FindResultScreensSecure();
        if (stageClearUI != null) stageClearUI.SetActive(true);
        else Debug.LogError("[GameManager] VictoryScreen을 찾을 수 없습니다.");

        BGMManager.Instance?.PlayVictoryBGM();
    }
}
