using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class CreditsPageSlider : MonoBehaviour
{
    [Header("텍스트 표시 영역")]
    [SerializeField] private RectTransform viewport;

    [Header("페이지 순서")]
    [Tooltip("Element 0 = PlanningPage, Element 1 = ArtPage")]
    [SerializeField] private RectTransform[] pages;

    [Header("화살표 버튼")]
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;

    [Header("페이드 전환")]
    [Tooltip("현재 페이지가 사라지고 다음 페이지가 나타나는 전체 시간")]
    [SerializeField, Min(0.01f)]
    private float fadeDuration = 0.6f;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    private readonly List<RectTransform> validPages =
        new List<RectTransform>();

    private readonly List<CanvasGroup> pageGroups =
        new List<CanvasGroup>();

    private Coroutine fadeRoutine;
    private int currentIndex;
    private bool isAnimating;
    private bool ready;

    private void OnEnable()
    {
        ready = Initialize();

        if (ready)
            ResetPages();
    }

    private bool Initialize()
    {
        validPages.Clear();
        pageGroups.Clear();

        if (viewport == null ||
            leftButton == null ||
            rightButton == null)
        {
            Debug.LogError(
                "[Credits] Viewport와 좌우 버튼을 연결하세요.",
                this
            );
            return false;
        }

        if (leftButton.transform.IsChildOf(viewport) ||
            rightButton.transform.IsChildOf(viewport))
        {
            Debug.LogError(
                "[Credits] 화살표는 Viewport 밖에 배치하세요.",
                this
            );
            return false;
        }

        if (pages != null)
        {
            foreach (RectTransform page in pages)
            {
                if (page == null || validPages.Contains(page))
                    continue;

                if (page.parent != viewport)
                {
                    Debug.LogError(
                        $"[Credits] {page.name}은 " +
                        "Viewport의 바로 아래 자식이어야 합니다.",
                        page
                    );
                    return false;
                }

                CanvasGroup group =
                    page.GetComponent<CanvasGroup>();

                if (group == null)
                    group = page.gameObject.AddComponent<CanvasGroup>();

                group.interactable = false;
                group.blocksRaycasts = false;

                validPages.Add(page);
                pageGroups.Add(group);
            }
        }

        if (validPages.Count < 2)
        {
            Debug.LogError(
                "[Credits] Pages에 기획팀과 아트팀 페이지를 연결하세요.",
                this
            );
            return false;
        }

        leftButton.onClick.RemoveListener(PreviousPage);
        rightButton.onClick.RemoveListener(NextPage);

        leftButton.onClick.AddListener(PreviousPage);
        rightButton.onClick.AddListener(NextPage);

        return true;
    }

    private void ResetPages()
    {
        StopFade();

        currentIndex = 0;

        for (int i = 0; i < validPages.Count; i++)
        {
            RectTransform page = validPages[i];

            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.pivot = new Vector2(0.5f, 0.5f);
            page.sizeDelta = Vector2.zero;
            page.anchoredPosition3D = Vector3.zero;
            page.localScale = Vector3.one;

            bool firstPage = i == 0;

            pageGroups[i].alpha = firstPage ? 1f : 0f;
            page.gameObject.SetActive(firstPage);
        }

        UpdateButtons();
    }

    public void NextPage()
    {
        ChangePage(currentIndex + 1);
    }

    public void PreviousPage()
    {
        ChangePage(currentIndex - 1);
    }

    private void ChangePage(int nextIndex)
    {
        if (!ready ||
            !isActiveAndEnabled ||
            isAnimating ||
            nextIndex < 0 ||
            nextIndex >= validPages.Count ||
            nextIndex == currentIndex)
        {
            return;
        }

        isAnimating = true;
        UpdateButtons();

        fadeRoutine = StartCoroutine(FadeToPage(nextIndex));
    }

    private IEnumerator FadeToPage(int nextIndex)
    {
        RectTransform outgoing = validPages[currentIndex];
        RectTransform incoming = validPages[nextIndex];

        CanvasGroup outgoingGroup = pageGroups[currentIndex];
        CanvasGroup incomingGroup = pageGroups[nextIndex];

        // 旧スライド処理で残った位置をリセット
        outgoing.anchoredPosition = Vector2.zero;
        incoming.anchoredPosition = Vector2.zero;

        incomingGroup.alpha = 0f;
        incoming.gameObject.SetActive(false);

        float halfDuration =
            Mathf.Max(0.01f, fadeDuration * 0.5f);

        // 현재 페이지를 서서히 숨김
        yield return FadeAlpha(
            outgoingGroup,
            1f,
            0f,
            halfDuration
        );

        outgoing.gameObject.SetActive(false);

        // 현재 페이지가 완전히 사라진 뒤 다음 페이지 표시
        incoming.gameObject.SetActive(true);

        yield return FadeAlpha(
            incomingGroup,
            0f,
            1f,
            halfDuration
        );

        currentIndex = nextIndex;
        isAnimating = false;
        fadeRoutine = null;

        UpdateButtons();

        if (showDebugLog)
        {
            Debug.Log(
                $"[Credits] 페이드 완료: {incoming.name}",
                this
            );
        }
    }

    private IEnumerator FadeAlpha(
        CanvasGroup group,
        float from,
        float to,
        float duration)
    {
        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = t * t * (3f - 2f * t);

            group.alpha = Mathf.Lerp(from, to, easedT);

            yield return null;
        }

        group.alpha = to;
    }

    private void UpdateButtons()
    {
        bool hasPrevious = currentIndex > 0;
        bool hasNext = currentIndex < validPages.Count - 1;

        if (leftButton != null)
        {
            leftButton.gameObject.SetActive(hasPrevious);
            leftButton.interactable =
                hasPrevious && !isAnimating;
        }

        if (rightButton != null)
        {
            rightButton.gameObject.SetActive(hasNext);
            rightButton.interactable =
                hasNext && !isAnimating;
        }
    }

    private void StopFade()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        isAnimating = false;
    }

    private void OnDisable()
    {
        StopFade();

        if (leftButton != null)
            leftButton.onClick.RemoveListener(PreviousPage);

        if (rightButton != null)
            rightButton.onClick.RemoveListener(NextPage);
    }
}