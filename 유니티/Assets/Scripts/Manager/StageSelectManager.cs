using UnityEngine;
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
    // Stage2_Panel, Stage3_Panel 자식의 Locked_Background + Locked_Icon을 묶은 부모 오브젝트
    // 없으면 Locked_Background / Locked_Icon 직접 연결해도 됨
    public GameObject stage2LockGroup;
    public GameObject stage3LockGroup;

    [Header("잠금 아이콘 (흔들기용, 순서대로: 2, 3)")]
    // Locked_Icon 오브젝트의 RectTransform 연결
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
    public float hoverRiseY = 20f;          // 호버 시 위로 올라가는 높이
    public float exitBelowY = -1200f;       // 카드 퇴장 시 내려가는 Y 위치
    public float centerX = 0f;             // 선택된 카드가 이동할 중앙 X 위치
    public float exitDuration = 0.35f;     // 다른 카드 퇴장 시간
    public float moveToCenterDuration = 0.45f; // 선택 카드 중앙 이동 시간
    public float bounceUpY = 60f;          // 중앙에서 위로 튀어오르는 높이
    public float bounceDuration = 0.2f;    // 튀어오르는 시간
    public float dropDuration = 0.4f;      // 튀고 나서 아래로 퇴장하는 시간

    // 세션 내 잠금 해제 상태
    private bool stage2Unlocked = false;
    private bool stage3Unlocked = false;

    // 애니메이션 진행 중 중복 클릭 방지
    private bool isAnimating = false;

    // 각 패널의 원래 위치 저장 (hover 복귀용)
    private Vector2 stage1Origin;
    private Vector2 stage2Origin;
    private Vector2 stage3Origin;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // 원래 위치 저장
        stage1Origin = stage1Panel.anchoredPosition;
        stage2Origin = stage2Panel.anchoredPosition;
        stage3Origin = stage3Panel.anchoredPosition;

        // 잠금 UI 초기화 (스테이지 1은 항상 해제 상태)
        RefreshLockUI();
    }

    void Update()
    {
        // P키 치트: 모든 스테이지 잠금 해제 (세션 내)
        if (Input.GetKeyDown(KeyCode.P))
        {
            UnlockAllStages();
        }
    }

    // 잠금 UI 갱신
    void RefreshLockUI()
    {
        if (stage2LockGroup != null) stage2LockGroup.SetActive(!stage2Unlocked);
        if (stage3LockGroup != null) stage3LockGroup.SetActive(!stage3Unlocked);
    }

    // P키 치트 - 모든 스테이지 해제
    void UnlockAllStages()
    {
        stage2Unlocked = true;
        stage3Unlocked = true;
        RefreshLockUI();
        Debug.Log("[치트] 모든 스테이지 잠금 해제");
    }

    // 스테이지 1 클리어 시 외부에서 호출 (추후 연동)
    public void OnStage1Cleared()
    {
        stage2Unlocked = true;
        stage3Unlocked = false; // Stage 2 클리어 후 3 해제는 별도 처리
        RefreshLockUI();
    }

    // 스테이지 잠금 여부 반환
    public bool IsStageUnlocked(int stageIndex)
    {
        if (stageIndex == 1) return true;
        if (stageIndex == 2) return stage2Unlocked;
        if (stageIndex == 3) return stage3Unlocked;
        return false;
    }

    // StageButtonHover에서 호출 - 호버 시 위로 올리기
    public void OnStageHoverEnter(int stageIndex)
    {
        if (isAnimating) return;
        RectTransform panel = GetPanel(stageIndex);
        Vector2 origin = GetOrigin(stageIndex);
        StartCoroutine(MoveToY(panel, origin.y + hoverRiseY, 0.15f));
    }

    // StageButtonHover에서 호출 - 호버 해제 시 원위치
    public void OnStageHoverExit(int stageIndex)
    {
        if (isAnimating) return;
        RectTransform panel = GetPanel(stageIndex);
        Vector2 origin = GetOrigin(stageIndex);
        StartCoroutine(MoveToY(panel, origin.y, 0.15f));
    }

    // StageButtonHover에서 호출 - 스테이지 클릭
    public void OnStageClicked(int stageIndex)
    {
        if (isAnimating) return;
        if (!IsStageUnlocked(stageIndex))
        {
            // 잠금 아이콘 흔들기
            ShakeLockIcon(stageIndex);
            return;
        }
        StartCoroutine(PlaySelectAnimation(stageIndex));
    }

    // 선택 애니메이션 전체 흐름
    IEnumerator PlaySelectAnimation(int stageIndex)
    {
        isAnimating = true;

        RectTransform selectedPanel = GetPanel(stageIndex);
        Vector2 selectedOrigin = GetOrigin(stageIndex);

        // 선택된 카드를 원위치로 먼저 복귀 (hover 상태일 수 있으니)
        selectedPanel.anchoredPosition = selectedOrigin;

        // --- 1단계: 선택 안 된 카드들 아래로 퇴장 ---
        Coroutine exitCoroutine = null;
        for (int i = 1; i <= 3; i++)
        {
            if (i == stageIndex) continue;
            RectTransform panel = GetPanel(i);
            exitCoroutine = StartCoroutine(MoveToY(panel, exitBelowY, exitDuration, EaseType.EaseIn));
        }
        // 퇴장 완료 대기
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

        // --- 5단계: 씬 전환 ---
        string sceneName = $"Stage {stageIndex}";
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    // --- 이징 타입 ---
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

    // Y축만 이동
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

    // X, Y 동시 이동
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

    // 잠금 아이콘 흔들기 호출
    void ShakeLockIcon(int stageIndex)
    {
        RectTransform icon = stageIndex == 2 ? stage2LockIcon : stage3LockIcon;
        if (icon == null) return;

        // 이미 흔들리는 중이면 기존 코루틴 중단 후 재시작 (연타 시에도 자연스럽게)
        if (stageIndex == 2)
        {
            if (shake2Coroutine != null) StopCoroutine(shake2Coroutine);
            shake2Coroutine = StartCoroutine(ShakeCoroutine(icon));
        }
        else
        {
            if (shake3Coroutine != null) StopCoroutine(shake3Coroutine);
            shake3Coroutine = StartCoroutine(ShakeCoroutine(icon));
        }
    }

    // 잠금 아이콘 부들부들 흔들기 코루틴
    IEnumerator ShakeCoroutine(RectTransform icon)
    {
        Vector2 originPos = icon.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            // 시간이 지날수록 진폭이 줄어들게 (감쇠)
            float damping = 1f - (elapsed / shakeDuration);
            float offsetX = Mathf.Sin(elapsed * shakeFrequency) * shakeStrength * damping;

            icon.anchoredPosition = originPos + new Vector2(offsetX, 0f);
            yield return null;
        }

        // 흔들기 끝나면 원위치로 정확히 복귀
        icon.anchoredPosition = originPos;
    }

    // 인덱스 → 패널 반환
    RectTransform GetPanel(int index)
    {
        if (index == 1) return stage1Panel;
        if (index == 2) return stage2Panel;
        return stage3Panel;
    }

    // 인덱스 → 원래 위치 반환
    Vector2 GetOrigin(int index)
    {
        if (index == 1) return stage1Origin;
        if (index == 2) return stage2Origin;
        return stage3Origin;
    }
}