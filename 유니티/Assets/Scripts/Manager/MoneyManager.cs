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

    void InitializeMoney()
    {
        if (DataManager.instance != null && DataManager.instance.goodsTable.Count > 0)
        {
            // ★ 수정: Start_Gold -> Start_Data 로 변경 (CSV 헤더명 및 DataManager와 일치)
            currentGold = DataManager.instance.goodsTable[0].Start_Data;

            // 만약 나중에 스테이지 선택 기능을 넣는다면 아래처럼 현재 스테이지 ID로 찾도록 확장할 수 있습니다.
            // int currentStageID = 40000; // 예시 스테이지 ID
            // var stageGoods = DataManager.instance.goodsTable.Find(x => x.ID == currentStageID);
            // if (stageGoods != null) currentGold = stageGoods.Start_Data;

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