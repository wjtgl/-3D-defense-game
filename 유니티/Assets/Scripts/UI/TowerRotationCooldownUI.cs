using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 기존 TowerRotator가 붙은 중앙 기지에 추가합니다.
// 실제 쿨타임을 읽기만 하며 회전이나 입력 처리는 변경하지 않습니다.
[DisallowMultipleComponent]
public class TowerRotationCooldownUI : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private TowerRotator towerRotator;
    [Tooltip("중앙 기지를 촬영하는 카메라. 비우면 Main Camera를 사용합니다.")]
    [SerializeField] private Camera worldCamera;
    [Tooltip("비우면 전용 Screen Space Overlay Canvas를 자동 생성합니다.")]
    [SerializeField] private Canvas uiCanvas;
    [Tooltip("비우면 TowerRotator가 계산한 실제 회전 중심을 따라갑니다.")]
    [SerializeField] private Transform followTarget;

    [Header("기지 기준 표시 위치")]
    public Vector3 worldOffset = new Vector3(0f, 5f, 0f);
    public Vector2 screenOffset = Vector2.zero;

    [Header("숫자")]
    public Color numberColor = Color.white;
    [Min(1f)] public float numberFontSize = 36f;
    [Tooltip("비우면 TMP 기본 폰트를 사용합니다. 숫자만 표시합니다.")]
    public TMP_FontAsset numberFont;

    [Header("시계 방향 쿨타임 휠")]
    public Color wheelColor = new Color(0f, 0.85f, 1f, 1f);
    [Min(10f)] public float wheelSize = 110f;

    [Header("페이드")]
    [Min(0f)] public float fadeInDuration = 0.2f;
    [Min(0f)] public float fadeOutDuration = 0.4f;

    private BaseTowerFeedbackAnchor feedbackAnchor;
    private RectTransform root;
    private CanvasGroup group;
    private Image wheel;
    private TextMeshProUGUI number;
    private Canvas ownedCanvas;
    private Sprite ringSprite;
    private Texture2D ringTexture;
    private bool wasCoolingDown;
    private float cooldownDuration;
    private float previousRemaining;
    private int lastShownNumber = -1;
    private TMP_FontAsset appliedFont;

    private void Awake()
    {
        if (towerRotator == null)
            towerRotator = GetComponent<TowerRotator>();

        if (towerRotator == null)
        {
            Debug.LogError("[RotationCooldownUI] TowerRotator를 연결하거나 같은 오브젝트에 붙여주세요.", this);
            enabled = false;
            return;
        }

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (uiCanvas != null && uiCanvas.rootCanvas.renderMode == RenderMode.WorldSpace)
        {
            Debug.LogError("[RotationCooldownUI] Screen Space Canvas를 연결하거나 UI Canvas를 비워주세요.", this);
            enabled = false;
            return;
        }

        CreateUI();
        ApplyAppearance();
        group.alpha = 0f;
    }

    private void CreateUI()
    {
        if (uiCanvas == null)
        {
            GameObject canvasObject = new GameObject(
                "RotationCooldownCanvas", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler));
            ownedCanvas = canvasObject.GetComponent<Canvas>();
            uiCanvas = ownedCanvas;
            ownedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ownedCanvas.sortingOrder = 20;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        GameObject panel = new GameObject(
            "TowerRotationCooldown", typeof(RectTransform), typeof(CanvasGroup));
        root = panel.GetComponent<RectTransform>();
        root.SetParent(uiCanvas.transform, false);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        group = panel.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        GameObject wheelObject = new GameObject("Wheel", typeof(RectTransform), typeof(Image));
        wheel = wheelObject.GetComponent<Image>();
        wheel.rectTransform.SetParent(root, false);
        CenterRect(wheel.rectTransform);
        wheel.sprite = CreateRingSprite();
        wheel.type = Image.Type.Filled;
        wheel.fillMethod = Image.FillMethod.Radial360;
        wheel.fillOrigin = (int)Image.Origin360.Top;
        // 남은 원호는 반시계 방향으로 채웁니다.
        // fillAmount가 감소하면 12시부터 시계 방향으로 비워집니다.
        wheel.fillClockwise = false;
        wheel.fillAmount = 1f;
        wheel.preserveAspect = true;
        wheel.raycastTarget = false;

        GameObject textObject = new GameObject(
            "Number", typeof(RectTransform), typeof(TextMeshProUGUI));
        number = textObject.GetComponent<TextMeshProUGUI>();
        number.rectTransform.SetParent(root, false);
        CenterRect(number.rectTransform);
        number.alignment = TextAlignmentOptions.Center;
        number.enableAutoSizing = false;
        number.raycastTarget = false;
        number.text = "";
    }

    private static void CenterRect(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    private void ApplyAppearance()
    {
        float size = Mathf.Max(10f, wheelSize);
        root.sizeDelta = Vector2.one * size;
        wheel.rectTransform.sizeDelta = Vector2.one * size;
        number.rectTransform.sizeDelta = Vector2.one * size;
        wheel.color = wheelColor;
        number.color = numberColor;
        number.fontSize = Mathf.Max(1f, numberFontSize);

        TMP_FontAsset desiredFont = numberFont != null ? numberFont : TMP_Settings.defaultFontAsset;
        if (desiredFont != null && appliedFont != desiredFont)
        {
            number.font = desiredFont;
            appliedFont = desiredFont;
        }
    }

    private void LateUpdate()
    {
        if (root == null || group == null)
            return;

        ApplyAppearance(); // 실행 중 Inspector 변경도 즉시 반영합니다.

        float remaining = towerRotator != null && towerRotator.isActiveAndEnabled
            ? towerRotator.RemainingCooldown : 0f;
        bool coolingDown = remaining > 0f;

        if (coolingDown && (!wasCoolingDown || remaining > previousRemaining + 0.01f))
        {
            // 별도 타이머 없이 실제 쿨타임 길이를 기준으로 표시합니다.
            cooldownDuration = Mathf.Max(remaining, towerRotator.rotationCooldown, 0.001f);
        }

        wheel.rectTransform.localRotation = Quaternion.identity;
        wheel.fillAmount = coolingDown
            ? Mathf.Clamp01(remaining / Mathf.Max(0.001f, cooldownDuration))
            : 0f;

        if (coolingDown || wasCoolingDown)
        {
            int seconds = coolingDown ? Mathf.Max(1, Mathf.CeilToInt(remaining)) : 0;
            if (seconds != lastShownNumber)
            {
                lastShownNumber = seconds;
                number.SetText("{0}", seconds);
            }
        }

        bool targetVisible = UpdateScreenPosition();
        float targetAlpha = coolingDown && targetVisible ? 1f : 0f;
        float fadeDuration = targetAlpha > group.alpha ? fadeInDuration : fadeOutDuration;
        group.alpha = fadeDuration <= 0f ? targetAlpha : Mathf.MoveTowards(
            group.alpha, targetAlpha, Time.unscaledDeltaTime / fadeDuration);

        previousRemaining = remaining;
        wasCoolingDown = coolingDown;
    }

    private bool UpdateScreenPosition()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;
        if (worldCamera == null || uiCanvas == null)
            return false;

        if (followTarget == null && towerRotator == null) return false;
        bool useRotatorCenter = towerRotator != null &&
            (followTarget == null || followTarget == towerRotator.transform);
        Vector3 anchor = useRotatorCenter ? towerRotator.RotationCenterWorld : followTarget.position;
        if (useRotatorCenter)
        {
            string key = towerRotator.gameObject.scene.name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
            if (key == "stage2")
            {
                if (feedbackAnchor == null) feedbackAnchor = towerRotator.GetComponent<BaseTowerFeedbackAnchor>();
                if (feedbackAnchor == null) feedbackAnchor = towerRotator.gameObject.AddComponent<BaseTowerFeedbackAnchor>();
                anchor = feedbackAnchor.CooldownBaseWorldPosition;
            }
        }
        Vector3 screenPoint = worldCamera.WorldToScreenPoint(anchor + worldOffset);
        if (screenPoint.z <= 0f) return false;

        RectTransform parentRect = root.parent as RectTransform;
        if (parentRect == null) return false;
        Canvas canvas = uiCanvas.rootCanvas;
        Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera;
        Vector2 screenPosition = new Vector2(screenPoint.x, screenPoint.y) + screenOffset;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, screenPosition, canvasCamera, out Vector2 localPoint))
            return false;

        root.localPosition = new Vector3(localPoint.x, localPoint.y, 0f);
        return true;
    }

    // 외부 이미지 없이 흰 링을 한 번 생성하고 Image.color로 색상을 적용합니다.
    private Sprite CreateRingSprite()
    {
        const int size = 128;
        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ringTexture.name = "RotationCooldownRingTexture";
        ringTexture.wrapMode = TextureWrapMode.Clamp;
        ringTexture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        float edge = 2f / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(Mathf.Min(
                    (0.95f - distance) / edge, (distance - 0.76f) / edge));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        ringTexture.SetPixels32(pixels);
        ringTexture.Apply(false, true);
        ringSprite = Sprite.Create(ringTexture, new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        ringSprite.name = "RotationCooldownRing";
        return ringSprite;
    }

    private void OnDisable()
    {
        if (group != null) group.alpha = 0f;
        wasCoolingDown = false;
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
        if (ownedCanvas != null) Destroy(ownedCanvas.gameObject);
        if (ringSprite != null) Destroy(ringSprite);
        if (ringTexture != null) Destroy(ringTexture);
    }
}
