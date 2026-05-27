using UnityEngine;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager instance;
    public int currentGold;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // 데이터 로딩 시간을 고려해 0.1초 뒤 초기화
        Invoke("InitializeMoney", 0.1f);
    }

    // 외부(GameManager)에서 씬 재로드 시 호출
    public void ResetMoney()
    {
        InitializeMoney();
    }

    void InitializeMoney()
    {
        if (DataManager.instance != null && DataManager.instance.goodsTable.Count > 0)
        {
            currentGold = DataManager.instance.goodsTable[0].Start_Data;
            Debug.Log($"<color=yellow>초기 재화 설정 완료: {currentGold}</color>");
        }
        else
        {
            Debug.LogError("재화 데이터를 로드할 수 없습니다. DataManager를 확인하세요.");
        }
    }

    public bool CanAfford(int amount) => currentGold >= amount;
    public void AddMoney(int amount) => currentGold += amount;

    public bool SpendMoney(int amount)
    {
        if (CanAfford(amount))
        {
            currentGold -= amount;
            return true;
        }
        Debug.Log("<color=red>잔액이 부족합니다!</color>");
        return false;
    }
}