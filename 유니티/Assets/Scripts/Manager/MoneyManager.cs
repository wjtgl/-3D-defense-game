using UnityEngine;
using UnityEngine.SceneManagement;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager instance;
    [Header("실시간 골드 상태 (자동 로드)")]
    public int currentGold;
    private bool isInitialized;
    public bool IsInitialized => isInitialized;

    private void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(gameObject); return; }
    }
    private void Start() { Invoke(nameof(SafetyInitialize), 0.2f); }
    private void OnDestroy() { if (instance == this) instance = null; }
    public void ResetMoney()
    {
        if (!DataReady())
        {
            Debug.LogWarning("[MoneyManager] CSV 로드를 기다립니다.");
            return;
        }
        InitializeMoney();
    }
    private bool DataReady() => DataManager.instance != null &&
        DataManager.instance.stageTable != null && DataManager.instance.stageTable.Count > 0;
    private void SafetyInitialize()
    {
        if (isInitialized) return;
        InitializeMoney();
        if (!isInitialized) Invoke(nameof(SafetyInitialize), 0.1f);
    }
    private void InitializeMoney()
    {
        if (!DataReady()) return;
        string sceneName = SceneManager.GetActiveScene().name;
        string key = sceneName.Replace(" ", "").Replace("_", "").ToLowerInvariant();
        int stageID = 40000;
        if (key == "stage2") stageID = 40001;
        else if (key == "stage3") stageID = 40002;
        else if (key != "stage1" && GameManager.instance != null && GameManager.instance.currentStageID >= 40000)
            stageID = GameManager.instance.currentStageID;
        StageData data = DataManager.instance.stageTable.Find(x => x.ID == stageID);
        currentGold = data != null ? data.Start_Data : DataManager.instance.stageTable[0].Start_Data;
        isInitialized = true;
        Debug.Log($"[MoneyManager] {sceneName}: 시작 골드 {currentGold}");
    }
    public bool CanAfford(int amount) => currentGold >= amount;
    public void AddMoney(int amount)
    {
        currentGold += amount;
        Debug.Log($"[골드 획득] +{amount} (현재 잔액: {currentGold})");
    }
    public bool SpendMoney(int amount)
    {
        if (!CanAfford(amount)) { Debug.Log("잔액이 부족합니다!"); return false; }
        currentGold -= amount;
        Debug.Log($"[골드 소비] -{amount} (현재 잔액: {currentGold})");
        return true;
    }
}
