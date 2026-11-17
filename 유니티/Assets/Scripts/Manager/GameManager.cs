using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;

// 스테이지 결과 UI를 단일 진입점으로 처리합니다.
// LOCKBIT 승패 판정과 제한시간은 FinalBossLockbit.cs에서 수행합니다.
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
    public GameObject gameOverUI;       // DefeatScreen
    public GameObject stageClearUI;    // VictoryScreen

    [Header("중앙 타워 피격 이펙트")]
    public GameObject baseDamageEffect;
    public Transform baseTowerTransform;

    // 승리와 패배가 동시에 실행되지 않도록 차단합니다.
    private bool resultDetermined = false;
    public bool IsResultDetermined => resultDetermined;

    // 결과 화면이 표시되는 시점의 기록을 고정합니다.
    public float LastResultElapsedTime { get; private set; }
    public bool HasResultElapsedTime { get; private set; }
    private int initializedSceneHandle = -1;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Start()
    {
        // 에디터에서 Stage 씬을 직접 실행했을 때 sceneLoaded가 누락되어도 보정.
        Scene activeScene = SceneManager.GetActiveScene();
        if (IsStageScene(activeScene.name) && initializedSceneHandle != activeScene.handle)
        {
            gameOverUI = null;
            stageClearUI = null;
            FindResultScreensSecure(activeScene);
            InitializeStageDirect(activeScene.name);
            initializedSceneHandle = activeScene.handle;
        }
    }

    private static bool IsStageScene(string name)
    {
        // 'Stage Select'를 게임 스테이지로 오인하지 않습니다.
        return Regex.IsMatch(name, @"^Stage\s*\d+$", RegexOptions.IgnoreCase);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsStageScene(scene.name)) return;

        // DontDestroyOnLoad된 매니저가 이전 씬 UI를 참조하지 않도록 초기화.
        gameOverUI = null;
        stageClearUI = null;
        FindResultScreensSecure(scene);
        InitializeStageDirect(scene.name);
        initializedSceneHandle = scene.handle;
    }

    // 비활성화된 VictoryScreen / DefeatScreen도 씬 계층에서 검색합니다.
    private void FindResultScreensSecure()
    {
        FindResultScreensSecure(SceneManager.GetActiveScene());
    }

    private void FindResultScreensSecure(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogWarning("[GameManager] 결과 UI를 검색할 유효한 씬이 없습니다.", this);
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (gameOverUI == null && t.name == "DefeatScreen")
                    gameOverUI = t.gameObject;

                if (stageClearUI == null && t.name == "VictoryScreen")
                    stageClearUI = t.gameObject;

                if (gameOverUI != null && stageClearUI != null)
                    return;
            }
        }
    }

    public void InitializeStageDirect(string loadedSceneName)
    {
        Time.timeScale = 1f;
        isGameOver = false;
        resultDetermined = false;
        LastResultElapsedTime = 0f;
        HasResultElapsedTime = false;

        if (gameOverUI == null || stageClearUI == null)
            FindResultScreensSecure();

        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);

        int stageNumber = 1;
        Match match = Regex.Match(loadedSceneName, @"\d+");
        if (match.Success)
        {
            int parsed;
            if (int.TryParse(match.Value, out parsed))
                stageNumber = parsed;
        }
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
                Debug.Log($"[GameManager] 스테이지 로드: {loadedSceneName}, ID={currentStageID}, 기지 HP={currentBaseHP}", this);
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
        Debug.LogWarning($"[GameManager] CSV StageTable 없음: 기본값 적용, ID={currentStageID}", this);
    }

    public void ResetGameManager()
    {
        isGameOver = false;
        resultDetermined = false;
        currentWaveIndex = 0;
        currentWaveID = 0;
        LastResultElapsedTime = 0f;
        HasResultElapsedTime = false;
        Time.timeScale = 1f;

        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);
    }

    public void TakeBaseDamage(int damage)
    {
        if (isGameOver || resultDetermined) return;
        currentBaseHP = Mathf.Max(0, currentBaseHP - Mathf.Max(0, damage));

        if (baseDamageEffect != null && baseTowerTransform != null)
        {
            GameObject effect = Instantiate(baseDamageEffect, baseTowerTransform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        SFXManager.Instance?.PlayBaseDamageSFX();
        if (currentBaseHP <= 0)
            TriggerGameOver();
    }

    private void CaptureResultTime()
    {
        WaveManager waveManager = WaveManager.Instance;
        HasResultElapsedTime = waveManager != null;
        LastResultElapsedTime = waveManager != null
            ? Mathf.Max(0f, waveManager.ElapsedTime)
            : 0f;
    }

    private void SaveBestTimeIfFaster()
    {
        if (!HasResultElapsedTime || LastResultElapsedTime <= 0f) return;

        string key = "BestTime_" + SceneManager.GetActiveScene().name;
        float previous = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (LastResultElapsedTime < previous)
        {
            PlayerPrefs.SetFloat(key, LastResultElapsedTime);
            PlayerPrefs.Save();
        }
    }

    // 보스 제한시간 종료 / 기지 HP 0 -> DefeatScreen만 표시
    public void TriggerGameOver()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true;
        CaptureResultTime();

        if (gameOverUI == null || stageClearUI == null)
            FindResultScreensSecure();

        if (stageClearUI != null)
            stageClearUI.SetActive(false);
        if (gameOverUI != null)
            gameOverUI.SetActive(true);
        else
            Debug.LogError("[GameManager] DefeatScreen을 찾을 수 없습니다. 씬의 Canvas 자식 이름을 확인하세요.", this);

        Debug.Log("[GameManager] 패배 확정: DefeatScreen 표시", this);
        Time.timeScale = 0f;
        BGMManager.Instance?.PlayDefeatBGM();
    }

    // LOCKBIT 처치 성공 / 일반 스테이지 클리어 -> VictoryScreen만 표시
    public void TriggerStageClear()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true;
        CaptureResultTime();
        // ResultScreenUI.OnEnable보다 먼저 저장해야 최고기록이 즉시 갱신됩니다.
        SaveBestTimeIfFaster();

        if (gameOverUI == null || stageClearUI == null)
            FindResultScreensSecure();

        if (gameOverUI != null)
            gameOverUI.SetActive(false);
        if (stageClearUI != null)
            stageClearUI.SetActive(true);
        else
            Debug.LogError("[GameManager] VictoryScreen을 찾을 수 없습니다. 씬의 Canvas 자식 이름을 확인하세요.", this);

        Debug.Log("[GameManager] 승리 확정: VictoryScreen 표시", this);
        Time.timeScale = 0f;
        BGMManager.Instance?.PlayVictoryBGM();
    }
}
