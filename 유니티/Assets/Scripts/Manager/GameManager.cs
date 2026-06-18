using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : 게임의 핵심 라이프 상태, 스테이지 전역 변수 동기화 및 다시하기 씬 리로드 데이터 리셋 마스터 핸들러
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

    [Header("현재 진행 중인 진짜 엑셀 웨이브 고유 ID")]
    public int currentWaveID = 0;

    [Header("게임 결과 UI 팝업 패널")]
    public GameObject gameOverUI;     // DefeatScreen
    public GameObject stageClearUI;   // VictoryScreen

    [Header("중앙 타워 피격 이펙트")]
    public GameObject baseDamageEffect;   // 피격 이펙트 프리팹
    public Transform baseTowerTransform;  // 중앙 타워 오브젝트 연결

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 씬 이름 검사 방어선 구축
        if (scene.name.StartsWith("Stage") || scene.name.Contains("Stage"))
        {
            isGameOver = false;
            Time.timeScale = 1f;

            // ★ [버그 완치 핵심 방어선]: 꺼져 있는(Deactive) UI 패널까지 하이러키 최하단까지 뒤져서 무조건 찾아냅니다.
            FindResultScreensSecure();

            // 데이터 정산 다이렉트 실행
            InitializeStageDirect(scene.name);
        }
    }

    /// <summary>
    /// ★ [비활성화 UI 무조건 추적 스캐너]
    /// 유니티에서 꺼진 채로 시작하는 DefeatScreen과 VictoryScreen 오브젝트를 강제로 찾아내 바인딩합니다.
    /// </summary>
    void FindResultScreensSecure()
    {
        // 1. 단순 Find로 먼저 시도
        gameOverUI = GameObject.Find("DefeatScreen");
        stageClearUI = GameObject.Find("VictoryScreen");

        // 2. 만약 꺼져 있어서 못 찾았다면, 씬에 깔려있는 모든 최상위 캔버스/오브젝트들을 뒤져서 수색합니다.
        if (gameOverUI == null || stageClearUI == null)
        {
            Transform[] allObjects = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (Transform t in allObjects)
            {
                // 오브젝트가 씬에 실제로 존재하는 실물인지 검증
                if (t.gameObject.scene.name == null) continue;

                if (gameOverUI == null && t.name == "DefeatScreen")
                {
                    gameOverUI = t.gameObject;
                }
                else if (stageClearUI == null && t.name == "VictoryScreen")
                {
                    stageClearUI = t.gameObject;
                }

                // 두 개 다 찾았으면 조기 종료
                if (gameOverUI != null && stageClearUI != null) break;
            }
        }

        // 디버그 로그로 바인딩 상태 확인용 안전장치
        if (gameOverUI == null) Debug.LogError("<color=red><b>[GameManager]</b></color> DefeatScreen 오브젝트를 하이러키에서 찾을 수 없습니다! 이름을 확인하세요.");
        if (stageClearUI == null) Debug.LogError("<color=red><b>[GameManager]</b></color> VictoryScreen 오브젝트를 하이러키에서 찾을 수 없습니다! 이름을 확인하세요.");
    }

    /// <summary>
    /// ★ [다시하기 전용 다이렉트 안전 리셋 엔진]
    /// </summary>
    public void InitializeStageDirect(string loadedSceneName)
    {
        if (DataManager.instance == null) return;

        Time.timeScale = 1f;
        isGameOver = false;

        // 주소가 확실히 잡힌 상태이므로 안전하게 꺼줍니다.
        if (gameOverUI != null) gameOverUI.SetActive(false);
        if (stageClearUI != null) stageClearUI.SetActive(false);

        currentStageID = loadedSceneName.Contains("Stage 2") ? 40001
                       : loadedSceneName.Contains("Stage 3") ? 40002
                       : 40000;

        StageData stageData = DataManager.instance.stageTable.Find(x => x.ID == currentStageID);
        if (stageData != null)
        {
            maxBaseHP = stageData.Start_HP;
            totalWaves = stageData.Total_Waves;

            currentBaseHP = maxBaseHP;
            currentWaveIndex = 0;
            currentWaveID = 0;

            Debug.Log($"<color=lime><b>[GameManager 리셋 완수]</b></color> HP: {currentBaseHP} | StageID: {currentStageID}");
        }
        else
        {
            maxBaseHP = 100; currentBaseHP = 100; totalWaves = 6;
            currentWaveIndex = 0; currentWaveID = 0;
        }

        if (MoneyManager.instance != null) MoneyManager.instance.ResetMoney();
    }

    public void ResetGameManager()
    {
        isGameOver = false;
        currentWaveIndex = 0;
        currentWaveID = 0;
    }

    public void TakeBaseDamage(int damage)
    {
        if (isGameOver) return;
        currentBaseHP = Mathf.Max(0, currentBaseHP - damage);

        // 피격 이펙트 재생
        if (baseDamageEffect != null && baseTowerTransform != null)
        {
            GameObject effect = Instantiate(baseDamageEffect, baseTowerTransform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        // 피격 사운드 재생
        SFXManager.Instance?.PlayBaseDamageSFX();

        if (currentBaseHP <= 0) TriggerGameOver();
    }

    void TriggerGameOver()
    {
        isGameOver = true;
        Time.timeScale = 0f;

        // ★ [완치 확인]: 이제 무조건 주소가 할당되어 있으므로 DefeatScreen이 칼같이 켜집니다!
        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true);
            Debug.Log("<color=red><b>[GameManager]</b></color> 본진 파괴! DefeatScreen UI 활성화 완료.");
        }
        else
        {
            // 만약에 대비한 하드코딩 방어 서치 격발 (2차 보험)
            FindResultScreensSecure();
            if (gameOverUI != null) gameOverUI.SetActive(true);
        }

        BGMManager.Instance?.PlayDefeatBGM();
    }

    public void TriggerStageClear()
    {
        Time.timeScale = 0f;

        if (stageClearUI != null)
        {
            stageClearUI.SetActive(true);
            Debug.Log("<color=cyan><b>[GameManager]</b></color> 스테이지 클리어! VictoryScreen UI 활성화 완료.");
        }
        else
        {
            FindResultScreensSecure();
            if (stageClearUI != null) stageClearUI.SetActive(true);
        }

        BGMManager.Instance?.PlayVictoryBGM();
    }
}