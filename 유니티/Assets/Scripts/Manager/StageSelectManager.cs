using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// 스테이지 선택 화면 전체를 관리하는 매니저
// Canvas 하위 빈 GameObject (예: StageSelectManager)에 붙임
public class StageSelectManager : MonoBehaviour
{
    public static StageSelectManager Instance { get; private set; }

    [Header("스테이지 패널 (순서대로: 1, 2, 3)")]
    public RectTransform stage1Panel;
    public RectTransform stage2Panel;
    public RectTransform stage3Panel;

    [Header("잠금 오브젝트 (순서대로: 2, 3)")]
    public GameObject stage2LockGroup;
    public GameObject stage3LockGroup;

    [Header("잠금 아이콘 (흔들기용, 순서대로: 2, 3)")]
    public RectTransform stage2LockIcon;
    public RectTransform stage3LockIcon;

    [Header("잠금 아이콘 흔들기 수치")]
    public float shakeStrength = 12f;   // 흔들리는 강도 (픽셀)
    public float shakeFrequency = 30f;  // 흔들리는 빠르기 (Hz)
    public float shakeDuration = 0.5f;  // 흔들리는 총 시간

    // 흔들기 코루틴 중복 방지용
    private Coroutine shake2Coroutine;
    private Coroutine shake3Coroutine;

    [Header("애니메이션 수치")]
    public float hoverRiseY = 20f;
    public float exitBelowY = -1200f;
    public float centerX = 0f;
    public float exitDuration = 0.35f;
    public float moveToCenterDuration = 0.45f;
    public float bounceUpY = 60f;
    public float bounceDuration = 0.2f;
    public float dropDuration = 0.4f;

    // 변수명 대소문자 매칭 및 전역 PlayerPrefs 데이터 연동화
    private bool stage2Unlocked = false;
    private bool stage3Unlocked = false;

    // 치트 해제는 실행 중에만 유지. PlayerPrefs에 저장하지 않음.
    private static bool cheatUnlockedThisSession = false;

    // Unity에서 Domain Reload를 끈 경우에도 새 게임 실행 시작 시 초기화.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionCheat()
    {
        cheatUnlockedThisSession = false;
        Instance = null;
    }

    // 애니메이션 진행 중 중복 클릭 방지
    private bool isAnimating = false;

    // 각 패널의 원래 위치 저장
    private Vector2 stage1Origin;
    private Vector2 stage2Origin;
    private Vector2 stage3Origin;

    // 잠금 아이콘들의 초기 로컬 위치 임시 저장용 변수 (흔들기 오차 누적 방지)
    private Vector2 stage2IconOriginPos;
    private Vector2 stage3IconOriginPos;

    void Awake()
    {
        // 싱글톤 안전핀 생성
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        // 원래 패널 위치 기록
        stage1Origin = stage1Panel.anchoredPosition;
        stage2Origin = stage2Panel.anchoredPosition;
        stage3Origin = stage3Panel.anchoredPosition;

        // ★ [중요] 잠금 아이콘의 진짜 원본 좌표 보존 (흔들기가 끝나거나 강제 종료될 때 튕김 방지)
        if (stage2LockIcon != null) stage2IconOriginPos = stage2LockIcon.anchoredPosition;
        if (stage3LockIcon != null) stage3IconOriginPos = stage3LockIcon.anchoredPosition;

        // ★ 유니티 데이터 세이브(PlayerPrefs) 기능과 연동하여 스테이지 해제 상태 불러오기
        // (1이면 해제, 0이면 잠금)
        stage2Unlocked = PlayerPrefs.GetInt("Stage2_Unlocked", 0) == 1;
        stage3Unlocked = PlayerPrefs.GetInt("Stage3_Unlocked", 0) == 1;

        // 잠금 UI 초기화
        RefreshLockUI();
    }

    void Update()
    {
        // F8을 한 번 누르면 이번 게임 실행 동안만 모든 스테이지 해제
        if (Input.GetKeyDown(KeyCode.F8))
        {
            UnlockAllStages();
        }
    }

    // 잠금 UI 갱신
    void RefreshLockUI()
    {
        if (stage2LockGroup != null)
            stage2LockGroup.SetActive(!(stage2Unlocked || cheatUnlockedThisSession));
        if (stage3LockGroup != null)
            stage3LockGroup.SetActive(!(stage3Unlocked || cheatUnlockedThisSession));
    }

    // F8 치트 - 이번 실행 동안만 모든 스테이지 해제 및 흔들기 안전 종료
    void UnlockAllStages()
    {
        if (shake2Coroutine != null)
        {
            StopCoroutine(shake2Coroutine);
            shake2Coroutine = null;
            if (stage2LockIcon != null) stage2LockIcon.anchoredPosition = stage2IconOriginPos;
        }
        if (shake3Coroutine != null)
        {
            StopCoroutine(shake3Coroutine);
            shake3Coroutine = null;
            if (stage3LockIcon != null) stage3LockIcon.anchoredPosition = stage3IconOriginPos;
        }

        // 정상 클리어 기록을 변경하지 않고 현재 실행에서만 해제한다.
        cheatUnlockedThisSession = true;
        RefreshLockUI();
        Debug.Log("<color=yellow><b>[F8 치트 활성화]</b></color> 이번 게임 실행 동안 모든 스테이지가 해제됩니다.");
    }

    public void OnStage1Cleared()
    {
        stage2Unlocked = true;
        PlayerPrefs.SetInt("Stage2_Unlocked", 1);
        PlayerPrefs.Save();
        RefreshLockUI();
    }

    public void OnStage2Cleared()
    {
        stage3Unlocked = true;
        PlayerPrefs.SetInt("Stage3_Unlocked", 1);
        PlayerPrefs.Save();
        RefreshLockUI();
    }

    public bool IsStageUnlocked(int stageIndex)
    {
        if (stageIndex == 1) return true;
        if (stageIndex == 2) return stage2Unlocked || cheatUnlockedThisSession;
        if (stageIndex == 3) return stage3Unlocked || cheatUnlockedThisSession;
        return false;
    }

    public void OnStageHoverEnter(int stageIndex)
    {
        if (isAnimating) return;
        RectTransform panel = GetPanel(stageIndex);
        Vector2 origin = GetOrigin(stageIndex);
        StartCoroutine(MoveToY(panel, origin.y + hoverRiseY, 0.15f));
    }

    public void OnStageHoverExit(int stageIndex)
    {
        if (isAnimating) return;
        RectTransform panel = GetPanel(stageIndex);
        Vector2 origin = GetOrigin(stageIndex);
        StartCoroutine(MoveToY(panel, origin.y, 0.15f));
    }

    public void OnStageClicked(int stageIndex)
    {
        if (isAnimating) return;

        if (!IsStageUnlocked(stageIndex))
        {
            ShakeLockIcon(stageIndex);
            return;
        }
        StartCoroutine(PlaySelectAnimation(stageIndex));
    }

    IEnumerator PlaySelectAnimation(int stageIndex)
    {
        isAnimating = true;

        RectTransform selectedPanel = GetPanel(stageIndex);
        Vector2 selectedOrigin = GetOrigin(stageIndex);

        selectedPanel.anchoredPosition = selectedOrigin;

        // --- 1단계: 선택 안 된 카드들 아래로 퇴장 ---
        for (int i = 1; i <= 3; i++)
        {
            if (i == stageIndex) continue;
            RectTransform panel = GetPanel(i);
            StartCoroutine(MoveToY(panel, exitBelowY, exitDuration, EaseType.EaseIn));
        }
        yield return new WaitForSeconds(exitDuration);

        // --- 2단계: 선택된 카드 중앙으로 이동 ---
        yield return StartCoroutine(MoveToXY(
            selectedPanel,
            new Vector2(centerX, selectedOrigin.y),
            moveToCenterDuration,
            EaseType.EaseOut
        ));

        // --- 3단계: 살짝 위로 튀어오르기 ---
        float centerY = selectedPanel.anchoredPosition.y;
        yield return StartCoroutine(MoveToY(selectedPanel, centerY + bounceUpY, bounceDuration, EaseType.EaseOut));

        // --- 4단계: 아래로 퇴장 ---
        yield return StartCoroutine(MoveToY(selectedPanel, exitBelowY, dropDuration, EaseType.EaseIn));

        // --- 5단계: ★ [로딩 씬 연동 완료] 대상 씬 이름을 저장하고 로딩 씬 호출 ───
        string targetSceneName = $"Stage {stageIndex}";

        PlayerPrefs.SetString("TargetScene", targetSceneName);
        PlayerPrefs.Save();

        // 곧바로 스테이지로 안 가고 로딩 씬으로 이동하여 바 게이지 연출 실행
        SceneManager.LoadScene("Loading scene");
    }

    enum EaseType { Linear, EaseIn, EaseOut }

    float Ease(float t, EaseType type)
    {
        switch (type)
        {
            case EaseType.EaseIn: return t * t;
            case EaseType.EaseOut: return 1f - (1f - t) * (1f - t);
            default: return t;
        }
    }

    IEnumerator MoveToY(RectTransform panel, float targetY, float duration, EaseType ease = EaseType.Linear)
    {
        float startY = panel.anchoredPosition.y;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Ease(Mathf.Clamp01(elapsed / duration), ease);
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, Mathf.Lerp(startY, targetY, t));
            yield return null;
        }
        panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, targetY);
    }

    IEnumerator MoveToXY(RectTransform panel, Vector2 target, float duration, EaseType ease = EaseType.Linear)
    {
        Vector2 start = panel.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Ease(Mathf.Clamp01(elapsed / duration), ease);
            panel.anchoredPosition = Vector2.Lerp(start, target, t);
            yield return null;
        }
        panel.anchoredPosition = target;
    }

    void ShakeLockIcon(int stageIndex)
    {
        RectTransform icon = stageIndex == 2 ? stage2LockIcon : stage3LockIcon;
        if (icon == null) return;

        if (stageIndex == 2)
        {
            if (shake2Coroutine != null) StopCoroutine(shake2Coroutine);
            shake2Coroutine = StartCoroutine(ShakeCoroutine(icon, stage2IconOriginPos));
        }
        else
        {
            if (shake3Coroutine != null) StopCoroutine(shake3Coroutine);
            shake3Coroutine = StartCoroutine(ShakeCoroutine(icon, stage3IconOriginPos));
        }
    }

    IEnumerator ShakeCoroutine(RectTransform icon, Vector2 originPos)
    {
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            float damping = 1f - (elapsed / shakeDuration);
            float offsetX = Mathf.Sin(elapsed * shakeFrequency) * shakeStrength * damping;

            icon.anchoredPosition = originPos + new Vector2(offsetX, 0f);
            yield return null;
        }

        icon.anchoredPosition = originPos;
    }

    RectTransform GetPanel(int index)
    {
        if (index == 1) return stage1Panel;
        if (index == 2) return stage2Panel;
        return stage3Panel;
    }

    Vector2 GetOrigin(int index)
    {
        if (index == 1) return stage1Origin;
        if (index == 2) return stage2Origin;
        return stage3Origin;
    }

    [ContextMenu("Reset Save Data")]
    public void ResetSaveData()
    {
        PlayerPrefs.DeleteKey("Stage2_Unlocked");
        PlayerPrefs.DeleteKey("Stage3_Unlocked");
        PlayerPrefs.Save();
        stage2Unlocked = false;
        stage3Unlocked = false;
        cheatUnlockedThisSession = false;
        RefreshLockUI();
        Debug.Log("[데이터] 모든 스테이지 잠금 세이브 데이터 초기화 완료");
    }
}