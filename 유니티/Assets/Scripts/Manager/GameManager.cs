using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;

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
    [Tooltip("선택 사항. 현재 씬의 명시적인 폭발 생성 지점. 비우면 Stage 2는 중앙 모델 기준으로 자동 계산합니다.")]
    public Transform baseDamageAnchor;

    private TowerRotator currentBaseRotator;
    private BaseTowerFeedbackAnchor currentBaseFeedback;
    private bool resultDetermined = false;
    public bool IsResultDetermined => resultDetermined;
    public float LastResultElapsedTime { get; private set; }
    public bool HasResultElapsedTime { get; private set; }
    private int initializedSceneHandle = -1;

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    private void OnDestroy() { if (instance == this) instance = null; }
    private void Start()
    {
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
        return Regex.IsMatch(name, @"^Stage\s*\d+$", RegexOptions.IgnoreCase);
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsStageScene(scene.name)) return;
        gameOverUI = null;
        stageClearUI = null;
        FindResultScreensSecure(scene);
        InitializeStageDirect(scene.name);
        initializedSceneHandle = scene.handle;
    }
    private void FindResultScreensSecure() { FindResultScreensSecure(SceneManager.GetActiveScene()); }
    private void FindResultScreensSecure(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogWarning("[GameManager] 결과 UI를 검색할 유효한 씬이 없습니다.", this);
            return;
        }
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (gameOverUI == null && t.name == "DefeatScreen") gameOverUI = t.gameObject;
                if (stageClearUI == null && t.name == "VictoryScreen") stageClearUI = t.gameObject;
                if (gameOverUI != null && stageClearUI != null) return;
            }
    }
    private void ResolveBaseReferences(Scene scene)
    {
        currentBaseRotator = null;
        currentBaseFeedback = null;
        if (baseDamageAnchor != null && baseDamageAnchor.gameObject.scene != scene)
            baseDamageAnchor = null;
        if (baseTowerTransform != null && baseTowerTransform.gameObject.scene != scene)
            baseTowerTransform = null;
        if (baseTowerTransform != null)
            currentBaseRotator = baseTowerTransform.GetComponentInParent<TowerRotator>(true);
        if (currentBaseRotator == null)
            foreach (TowerRotator rotator in FindObjectsByType<TowerRotator>(FindObjectsSortMode.None))
                if (rotator.gameObject.scene == scene) { currentBaseRotator = rotator; break; }
        if (currentBaseRotator == null) return;
        if (baseTowerTransform == null) baseTowerTransform = currentBaseRotator.transform;
        string sceneKey = scene.name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
        if (sceneKey != "stage2") return;
        currentBaseFeedback = currentBaseRotator.GetComponent<BaseTowerFeedbackAnchor>();
        if (currentBaseFeedback == null)
            currentBaseFeedback = currentBaseRotator.gameObject.AddComponent<BaseTowerFeedbackAnchor>();
    }
    public void InitializeStageDirect(string loadedSceneName)
    {
        Time.timeScale = 1f;
        isGameOver = false;
        resultDetermined = false;
        LastResultElapsedTime = 0f;
        HasResultElapsedTime = false;
        ResolveBaseReferences(SceneManager.GetActiveScene());
        if (gameOverUI == null || stageClearUI == null) FindResultScreensSecure();
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);
        int stageNumber = 1;
        Match match = Regex.Match(loadedSceneName, @"\d+");
        if (match.Success)
        {
            int parsed;
            if (int.TryParse(match.Value, out parsed)) stageNumber = parsed;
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
            else SetDefaultStageData();
        }
        else SetDefaultStageData();
        if (MoneyManager.instance != null) MoneyManager.instance.ResetMoney();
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
        Scene scene = SceneManager.GetActiveScene();
        if (baseTowerTransform == null || baseTowerTransform.gameObject.scene != scene ||
            (currentStageID == 40001 && currentBaseFeedback == null))
            ResolveBaseReferences(scene);
        if (baseDamageEffect != null)
        {
            Vector3 position = Vector3.zero;
            bool valid = false;
            if (baseDamageAnchor != null && baseDamageAnchor.gameObject.scene == scene)
            { position = baseDamageAnchor.position; valid = true; }
            else if (currentBaseFeedback != null && currentBaseFeedback.IsStage2)
            { position = currentBaseFeedback.DamageWorldPosition; valid = true; }
            else if (baseTowerTransform != null)
            { position = baseTowerTransform.position; valid = true; }
            if (valid)
            {
                GameObject effect = Instantiate(baseDamageEffect, position, Quaternion.identity);
                Destroy(effect, 2f);
            }
            else Debug.LogWarning("[GameManager] 현재 씬의 중앙 기지를 찾지 못해 피격 이펙트를 생성하지 않았습니다.", this);
        }
        SFXManager.Instance?.PlayBaseDamageSFX();
        if (currentBaseHP <= 0) TriggerGameOver();
    }
    private void CaptureResultTime()
    {
        WaveManager waveManager = WaveManager.Instance;
        HasResultElapsedTime = waveManager != null;
        LastResultElapsedTime = waveManager != null ? Mathf.Max(0f, waveManager.ElapsedTime) : 0f;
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
    public void TriggerGameOver()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true;
        CaptureResultTime();
        if (gameOverUI == null || stageClearUI == null) FindResultScreensSecure();
        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (gameOverUI != null) gameOverUI.SetActive(true);
        else Debug.LogError("[GameManager] DefeatScreen을 찾을 수 없습니다. 씬의 Canvas 자식 이름을 확인하세요.", this);
        Debug.Log("[GameManager] 패배 확정: DefeatScreen 표시", this);
        Time.timeScale = 0f;
        BGMManager.Instance?.PlayDefeatBGM();
    }
    public void TriggerStageClear()
    {
        if (resultDetermined) return;
        resultDetermined = true;
        isGameOver = true;
        CaptureResultTime();
        SaveBestTimeIfFaster();
        if (gameOverUI == null || stageClearUI == null) FindResultScreensSecure();
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(true);
        else Debug.LogError("[GameManager] VictoryScreen을 찾을 수 없습니다. 씬의 Canvas 자식 이름을 확인하세요.", this);
        Debug.Log("[GameManager] 승리 확정: VictoryScreen 표시", this);
        Time.timeScale = 0f;
        BGMManager.Instance?.PlayVictoryBGM();
    }
}
