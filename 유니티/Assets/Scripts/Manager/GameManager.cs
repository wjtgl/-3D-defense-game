using UnityEngine;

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

    void Awake()
    {
        if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        Invoke("InitializeStage", 0.1f);
    }

    void InitializeStage()
    {
        if (DataManager.instance == null) return;

        StageData stageData = DataManager.instance.stageTable.Find(x => x.ID == currentStageID);
        if (stageData != null)
        {
            maxBaseHP = stageData.Start_HP;
            totalWaves = stageData.Total_Waves;
            currentBaseHP = maxBaseHP;
            isGameOver = false;
            Debug.Log($"<color=green>[GameManager] {stageData.Stage_Name} 연동 성공!</color> HP: {currentBaseHP}, Waves: {totalWaves}");
        }
    }

    // 몬스터가 기지 최종점에 도달 시 호출받는 타격 연산부
    public void TakeBaseDamage(int damage)
    {
        if (isGameOver) return;

        currentBaseHP -= damage;
        currentBaseHP = Mathf.Max(0, currentBaseHP);
        Debug.Log($"<color=red><b>[기지 피격]</b></color> 기지 타격 발생! 남은 기지 HP: {currentBaseHP}/{maxBaseHP}");

        if (currentBaseHP <= 0) TriggerGameOver();
    }

    void TriggerGameOver()
    {
        isGameOver = true;
        Debug.Log("<color=red><b>[GAME OVER]</b></color> 중앙 기지가 함락되었습니다.");
    }

    public void TriggerStageClear()
    {
        Debug.Log("<color=cyan><b>[STAGE CLEAR]</b></color> 모든 웨이브 디펜스 성공!");
    }
}