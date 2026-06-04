using UnityEngine;
using UnityEngine.SceneManagement; // ★ 씬 이름을 실시간으로 파악하기 위해 필수 추가

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager instance;

    [Header("실시간 골드 상태 (자동 로드)")]
    public int currentGold;

    private bool isInitialized = false; // ★ 중복 초기화 방지 및 로드 완료 체크 플래그

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // GameManager가 먼저 호출하지 않았을 때를 대비한 0.2초 안전 백업 자동 실행 규칙
        Invoke("SafetyInitialize", 0.2f);
    }

    /// <summary>
    /// 외부(GameManager 등)에서 씬 시작 시 즉시 재화를 초기화하기 위해 강제 호출하는 함수
    /// </summary>
    public void ResetMoney()
    {
        // ★ [핵심 버그 방어 조치]
        // 만약 GameManager가 너무 빨리(0프레임에) 이 함수를 호출해서 아직 DataManager가 준비되지 않았다면,
        // 에러를 뿜지 않고 부드럽게 넘긴 뒤 조금 뒤에 실행될 SafetyInitialize에서 처리하도록 차단합니다.
        if (DataManager.instance == null || DataManager.instance.stageTable == null || DataManager.instance.stageTable.Count == 0)
        {
            Debug.LogWarning("[MoneyManager] DataManager가 아직 CSV 파싱 중입니다. 로드가 끝난 후 재화가 자동 설정됩니다.");
            return;
        }

        InitializeMoney();
    }

    /// <summary>
    /// Start() 이후 호출되는 안전 초기화 백업 장치
    /// </summary>
    void SafetyInitialize()
    {
        if (isInitialized) return; // GameManager에 의해 이미 초기화가 끝났다면 통과
        InitializeMoney();
    }

    /// <summary>
    /// 씬 이름을 기반으로 엑셀의 정확한 시작 골드를 주입하는 진짜 실행부
    /// </summary>
    void InitializeMoney()
    {
        // 이중 검증 안전핀
        if (DataManager.instance == null || DataManager.instance.stageTable == null || DataManager.instance.stageTable.Count == 0)
            return;

        // 1. 현재 활성화된 유니티 씬의 이름을 추출합니다.
        string currentSceneName = SceneManager.GetActiveScene().name;

        // 2. 기본값 타겟 스테이지 ID는 40000(Stage_1)으로 세팅합니다.
        int targetStageID = 40000;

        // 3. 씬 이름에 맞춰 기획서 테이블 ID 매칭 (Waypoints.cs의 씬 분기 공식과 100% 동기화)
        if (currentSceneName.Contains("Stage 1") || currentSceneName.Contains("stage1"))
        {
            targetStageID = 40000; // Stage_1
        }
        else if (currentSceneName.Contains("Stage 2") || currentSceneName.Contains("stage2"))
        {
            targetStageID = 40001; // Stage_2
        }
        else if (currentSceneName.Contains("Stage 3") || currentSceneName.Contains("stage3"))
        {
            targetStageID = 40002; // Stage_3
        }
        else
        {
            // 예외 방어코드: 씬 이름이 특이하다면 GameManager에 세팅된 값을 백업용으로 활용
            if (GameManager.instance != null && GameManager.instance.currentStageID >= 40000)
            {
                targetStageID = GameManager.instance.currentStageID;
            }
        }

        // 4. 엑셀 stageTable에서 현재 스테이지 ID에 딱 맞는 줄(Row)을 검색합니다.
        StageData currentStageData = DataManager.instance.stageTable.Find(x => x.ID == targetStageID);

        if (currentStageData != null)
        {
            currentGold = currentStageData.Start_Data;
            isInitialized = true; // 초기화 성공 마킹
            Debug.Log($"<color=gold><b>[재화 동기화 완료]</b></color> 씬: [{currentSceneName}] ➡️ 시작 골드 세팅: {currentGold} Gold");
        }
        else
        {
            // 백업 예외 처리: 데이터 시트에서 못 찾을 경우 0번째 디폴트 값(Stage 1)으로 안전핀 가동
            currentGold = DataManager.instance.stageTable[0].Start_Data;
            isInitialized = true;
            Debug.LogWarning($"[MoneyManager] 씬 이름 매칭 실패로 기본 재화({currentGold})로 대체 세팅되었습니다.");
        }
    }

    public bool CanAfford(int amount) => currentGold >= amount;

    public void AddMoney(int amount)
    {
        currentGold += amount;
        Debug.Log($"<color=lime>[골드 획득]</color> +{amount} Gold (현재 잔액: {currentGold})");
    }

    public bool SpendMoney(int amount)
    {
        if (CanAfford(amount))
        {
            currentGold -= amount;
            Debug.Log($"<color=orange>[골드 소비]</color> -{amount} Gold (현재 잔액: {currentGold})");
            return true;
        }

        Debug.Log("<color=red>잔액이 부족하여 건설하거나 업그레이드할 수 없습니다!</color>");
        return false;
    }
}