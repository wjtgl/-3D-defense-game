using UnityEngine;
using UnityEngine.SceneManagement;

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

    // ★ [신규 추가]: 현재 씬에서 흐르고 있는 진짜 엑셀 고유 웨이브 ID (Ex: 50000, 50001)
    [Header("현재 진행 중인 진짜 엑셀 웨이브 고유 ID")]
    public int currentWaveID = 0;

    [Header("게임오버 UI 팝업 패널")]
    public GameObject gameOverUI;

    void Awake()
    {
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.StartsWith("Stage"))
        {
            CancelInvoke("InitializeStage"); // 중복 예약 방지
                                             // 씬 로드 즉시 isGameOver 리셋 (WaveManager보다 먼저)
            isGameOver = false;
            Time.timeScale = 1f;
            Invoke("InitializeStage", 0.1f);
        }
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void InitializeStage()
    {
        if (DataManager.instance == null) return;
        Time.timeScale = 1f;
        if (gameOverUI != null) gameOverUI.SetActive(false);

        StageData stageData = DataManager.instance.stageTable.Find(x => x.ID == currentStageID);
        if (stageData != null)
        {
            maxBaseHP = stageData.Start_HP; totalWaves = stageData.Total_Waves;
            currentBaseHP = maxBaseHP; isGameOver = false; currentWaveIndex = 0; currentWaveID = 0;
        }
        if (MoneyManager.instance != null) MoneyManager.instance.ResetMoney();
    }

    public void TakeBaseDamage(int damage)
    {
        if (isGameOver) return;
        currentBaseHP = Mathf.Max(0, currentBaseHP - damage);
        if (currentBaseHP <= 0) TriggerGameOver();
    }

    void TriggerGameOver()
    {
        isGameOver = true; Time.timeScale = 0f;
        if (gameOverUI != null) gameOverUI.SetActive(true);

        BGMManager.Instance?.PlayDefeatBGM();
    }

    public void TriggerStageClear() { Debug.Log("<color=cyan><b>[STAGE CLEAR]</b></color> 성공!"); }
}