using UnityEngine;

public class CheatManager : MonoBehaviour
{
    public static CheatManager instance;

    [Header("치트 설정")]
    public int goldAmount = 10000; // 한 번에 추가될 골드 양

    void Awake()
    {
        // 싱글톤 설정 (어디서든 접근 가능하게)
        if (instance == null)
        {
            instance = this;
            // 씬이 넘어가도 치트 매니저가 유지되길 원하면 아래 주석 해제
            // DontDestroyOnLoad(gameObject); 
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // [G] 키: 골드 10,000 추가
        if (Input.GetKeyDown(KeyCode.G))
        {
            AddGoldCheat();
        }

        // [Delete] 키: 골드 초기화 (0원 만들기 - 잔액 부족 테스트용)
        if (Input.GetKeyDown(KeyCode.Delete))
        {
            ResetGoldCheat();
        }
    }

    // 1. 골드 추가 함수
    public void AddGoldCheat()
    {
        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.AddMoney(goldAmount);
            Debug.Log($"<color=green>[Cheat]</color> 골드 {goldAmount} 추가 완료! 현재 자금: {MoneyManager.instance.currentGold}");
        }
        else
        {
            Debug.LogError("MoneyManager 인스턴스를 찾을 수 없습니다!");
        }
    }

    // 2. 골드 초기화 함수
    void ResetGoldCheat()
    {
        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.currentGold = 0;
            Debug.Log("<color=red>[Cheat]</color> 모든 골드가 초기화되어 0원이 되었습니다.");
        }
    }
}
