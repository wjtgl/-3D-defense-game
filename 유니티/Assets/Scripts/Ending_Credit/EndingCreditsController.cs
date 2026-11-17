using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EndingCreditsController : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private TextMeshProUGUI creditsText;
    [SerializeField] private Button backButton;

    [Header("텍스트 설정")]
    [SerializeField, Min(1f)]
    private float fontSize = 20f;

    [SerializeField]
    private float lineSpacing = 15f;

    [SerializeField, Min(0f)]
    private float horizontalPadding = 80f;

    [Tooltip("텍스트 전체 배율. Font Size와 함께 크기를 조절합니다.")]
    [SerializeField, Min(0.01f)]
    private float textScale = 1f;

    [Header("이동 설정")]
    [SerializeField, Min(1f)]
    private float scrollSpeed = 30f;

    [SerializeField, Min(0f)]
    private float startDelay = 3f;

    [SerializeField, Min(0f)]
    private float outsidePadding = 30f;

    [Header("씬 이동")]
    [SerializeField]
    private string mainMenuSceneName = "Main Menu";

    private Coroutine creditsRoutine;
    private bool isLeaving;

    private void Awake()
    {
        if (backButton != null)
        {
            backButton.gameObject.SetActive(true);
            backButton.interactable = true;
            backButton.onClick.AddListener(GoToMainMenu);
            backButton.transform.SetAsLastSibling();
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (viewport == null || creditsText == null)
        {
            Debug.LogError(
                "[EndingCredits] Viewport와 Credits Text를 연결하세요.",
                this
            );
            return;
        }

        if (creditsText.rectTransform.parent != viewport)
        {
            Debug.LogError(
                "[EndingCredits] CreditsText는 Viewport의 " +
                "바로 아래 자식이어야 합니다.",
                this
            );
            return;
        }

        creditsRoutine = StartCoroutine(PlayCredits());
    }

    private IEnumerator PlayCredits()
    {
        // 초기 레이아웃 계산 중 텍스트가 먼저 노출되지 않게 숨김
        float originalAlpha = creditsText.alpha;
        creditsText.alpha = 0f;

        Canvas.ForceUpdateCanvases();

        RectTransform content = creditsText.rectTransform;

        // Viewport 상단 중앙 기준
        content.anchorMin = new Vector2(0.5f, 1f);
        content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.localRotation = Quaternion.identity;
        content.localScale = Vector3.one * textScale;
        content.anchoredPosition3D = Vector3.zero;

        creditsText.enableAutoSizing = false;
        creditsText.fontSize = fontSize;
        creditsText.lineSpacing = lineSpacing;
        creditsText.alignment = TextAlignmentOptions.Top;
        creditsText.overflowMode = TextOverflowModes.Overflow;
        creditsText.raycastTarget = false;

        // 先頭の空行・空白を除去
        creditsText.text = creditsText.text.TrimStart();

        // 表示幅をViewport座標からテキスト座標に換算
        float visibleWidth = Mathf.Max(
            1f,
            viewport.rect.width - horizontalPadding * 2f
        );

        float localWidth = visibleWidth / textScale;

        content.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            localWidth
        );

        Vector2 preferredSize = creditsText.GetPreferredValues(
            creditsText.text,
            localWidth,
            Mathf.Infinity
        );

        content.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            Mathf.Max(1f, preferredSize.y)
        );

        // サイズ変更後に実際の文字配置を確定
        Canvas.ForceUpdateCanvases();
        creditsText.ForceMeshUpdate();

        if (creditsText.textInfo.characterCount == 0)
        {
            creditsText.alpha = originalAlpha;
            Debug.LogWarning(
                "[EndingCredits] クレジットのテキストが空です。",
                this
            );

            creditsRoutine = null;
            yield break;
        }

        Bounds bounds = creditsText.textBounds;

        // 実際に描画される文字の上下端を使用
        float textTop = bounds.max.y * textScale;
        float textBottom = bounds.min.y * textScale;

        float startY =
            -viewport.rect.height -
            outsidePadding -
            textTop;

        float endY =
            outsidePadding -
            textBottom;

        content.anchoredPosition =
            new Vector2(0f, startY);

        creditsText.alpha = originalAlpha;

        float elapsed = 0f;

        while (elapsed < startDelay)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        while (!isLeaving)
        {
            Vector2 position = content.anchoredPosition;

            position.y = Mathf.MoveTowards(
                position.y,
                endY,
                scrollSpeed * Time.unscaledDeltaTime
            );

            content.anchoredPosition = position;

            if (position.y >= endY)
                break;

            yield return null;
        }

        creditsRoutine = null;
    }

    public void GoToMainMenu()
    {
        if (isLeaving)
            return;

        if (!Application.CanStreamedLevelBeLoaded(
            mainMenuSceneName))
        {
            Debug.LogError(
                $"[EndingCredits] 씬을 불러올 수 없습니다: " +
                $"{mainMenuSceneName}",
                this
            );
            return;
        }

        isLeaving = true;

        if (backButton != null)
            backButton.interactable = false;

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDisable()
    {
        if (creditsRoutine != null)
        {
            StopCoroutine(creditsRoutine);
            creditsRoutine = null;
        }
    }

    private void OnDestroy()
    {
        if (backButton != null)
            backButton.onClick.RemoveListener(GoToMainMenu);
    }
}