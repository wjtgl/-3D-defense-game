using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// WaveManager 등 일반 Update/LateUpdate 처리 후 결과 화면의 HUD를 정리합니다.
[DefaultExecutionOrder(10000)]
public class MenuManager : MonoBehaviour
{
    public static MenuManager instance;

    [Header("메뉴 패널")]
    public GameObject menuPanel;
    public CanvasGroup menuCanvasGroup;
    public GameObject menuBackgroundPanel;

    [Header("패널 애니메이션 설정")]
    public float animDuration = 0.3f;

    [Header("설정 패널")]
    public GameObject settingsUI;

    [Header("결과 화면에서 숨길 게임 버튼")]
    public GameObject menuButtonObject;
    public GameObject timeSpeedButtonObject;
    public GameObject waveSkipButtonObject;

    [Header("승리 / 패배 화면")]
    public GameObject victoryScreen;
    public GameObject defeatScreen;

    private bool isMenuOpen;
    private bool isSettingsOpen;
    private Coroutine animCoroutine;
    private Coroutine settingsCoroutine;
    private CanvasGroup settingsCanvasGroup;
    private bool resultHUDHidden;
    private bool menuButtonWasActive;
    private bool timeSpeedButtonWasActive;

    private void Awake()
    {
        instance = this;
        BindSceneObjects();
    }

    private void Start()
    {
        BindSceneObjects();
        ClosePanelsImmediately();

        if (IsResultScreenActive())
            HideResultHUD();
    }

    private void BindSceneObjects()
    {
        // 같은 씬에서 비활성 상태인 결과 화면도 검색합니다.
        if (menuButtonObject == null) menuButtonObject = FindSceneObject("Menu_Button");
        if (timeSpeedButtonObject == null) timeSpeedButtonObject = FindSceneObject("TimeSpeedButton");
        if (waveSkipButtonObject == null) waveSkipButtonObject = FindSceneObject("Wave_Skip");
        if (victoryScreen == null) victoryScreen = FindSceneObject("VictoryScreen");
        if (defeatScreen == null) defeatScreen = FindSceneObject("DefeatScreen");

        if (menuCanvasGroup == null && menuPanel != null)
            menuCanvasGroup = menuPanel.GetComponent<CanvasGroup>();
        if (settingsUI != null)
            settingsCanvasGroup = settingsUI.GetComponent<CanvasGroup>();
    }

    private GameObject FindSceneObject(string objectName)
    {
        if (!gameObject.scene.IsValid()) return null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            Transform found = FindRecursive(root.transform, objectName);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private Transform FindRecursive(Transform current, string objectName)
    {
        if (current.name == objectName) return current;
        for (int i = 0; i < current.childCount; i++)
        {
            Transform found = FindRecursive(current.GetChild(i), objectName);
            if (found != null) return found;
        }
        return null;
    }

    private bool IsResultScreenActive()
    {
        return (GameManager.instance != null && GameManager.instance.isGameOver) ||
               (victoryScreen != null && victoryScreen.activeInHierarchy) ||
               (defeatScreen != null && defeatScreen.activeInHierarchy);
    }

    private void Update()
    {
        if (IsResultScreenActive())
        {
            HideResultHUD();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && menuCanvasGroup != null)
            OnClickMenuButton();
    }

    private void LateUpdate()
    {
        if (IsResultScreenActive())
        {
            // WaveManager가 Skip을 다시 표시해도 마지막에 숨깁니다.
            HideResultHUD();
        }
        else if (resultHUDHidden)
        {
            resultHUDHidden = false;
            if (menuButtonObject != null) menuButtonObject.SetActive(menuButtonWasActive);
            if (timeSpeedButtonObject != null) timeSpeedButtonObject.SetActive(timeSpeedButtonWasActive);
            // Wave_Skip의 재표시는 WaveManager가 담당합니다.
        }
    }

    private void HideResultHUD()
    {
        if (!resultHUDHidden)
        {
            menuButtonWasActive = menuButtonObject != null && menuButtonObject.activeSelf;
            timeSpeedButtonWasActive = timeSpeedButtonObject != null && timeSpeedButtonObject.activeSelf;
            resultHUDHidden = true;
        }

        ClosePanelsImmediately();
        SetInactive(menuButtonObject);
        SetInactive(timeSpeedButtonObject);
        SetInactive(waveSkipButtonObject);
        // 시간과 BGM은 변경하지 않고 승리/패배 처리 상태를 유지합니다.
    }

    private static void SetInactive(GameObject target)
    {
        if (target != null && target.activeSelf)
            target.SetActive(false);
    }

    private static void HideCanvasGroup(CanvasGroup target)
    {
        if (target == null) return;
        target.alpha = 0f;
        target.interactable = false;
        target.blocksRaycasts = false;
    }

    private void StopPanelAnimations()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        if (settingsCoroutine != null) StopCoroutine(settingsCoroutine);
        animCoroutine = null;
        settingsCoroutine = null;
    }

    private void ClosePanelsImmediately()
    {
        StopPanelAnimations();
        isMenuOpen = false;
        isSettingsOpen = false;
        HideCanvasGroup(menuCanvasGroup);
        HideCanvasGroup(settingsCanvasGroup);
        SetInactive(menuPanel);
        SetInactive(menuBackgroundPanel);
        SetInactive(settingsUI);
    }

    // Menu_Button On Click() 연결 유지
    public void OnClickMenuButton()
    {
        if (IsResultScreenActive()) return;
        if (isMenuOpen) CloseMenu();
        else OpenMenu();
    }

    public void OpenMenu()
    {
        if (IsResultScreenActive() || menuPanel == null) return;
        isMenuOpen = true;
        Time.timeScale = 0f;
        if (BGMManager.Instance != null) BGMManager.Instance.PauseBGM();
        menuPanel.SetActive(true);
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(true);
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(AnimatePanel(menuCanvasGroup, true, animDuration));
    }

    public void CloseMenu()
    {
        if (IsResultScreenActive())
        {
            HideResultHUD();
            return;
        }
        if (menuCanvasGroup == null) return;
        if (isSettingsOpen) CloseSettings();
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(CloseMenuCoroutine());
    }

    private IEnumerator CloseMenuCoroutine()
    {
        yield return StartCoroutine(AnimatePanel(menuCanvasGroup, false, animDuration));
        if (IsResultScreenActive())
        {
            HideResultHUD();
            yield break;
        }
        if (menuCanvasGroup == null) yield break;
        SetInactive(menuPanel);
        SetInactive(menuBackgroundPanel);
        isMenuOpen = false;
        animCoroutine = null;
        Time.timeScale = 1f;
        if (BGMManager.Instance != null) BGMManager.Instance.ResumeBGM();
    }

    public void OnClickSetting()
    {
        if (IsResultScreenActive()) return;
        if (isSettingsOpen) CloseSettings();
        else OpenSettings();
    }

    public void OpenSettings()
    {
        if (IsResultScreenActive() || settingsUI == null) return;
        isSettingsOpen = true;
        settingsUI.transform.SetAsLastSibling();
        settingsUI.SetActive(true);
        if (settingsCoroutine != null) StopCoroutine(settingsCoroutine);
        settingsCoroutine = StartCoroutine(AnimatePanel(settingsCanvasGroup, true, animDuration));
    }

    public void CloseSettings()
    {
        if (settingsUI == null) return;
        if (settingsCoroutine != null) StopCoroutine(settingsCoroutine);
        settingsCoroutine = StartCoroutine(CloseSettingsCoroutine());
    }

    private IEnumerator CloseSettingsCoroutine()
    {
        yield return StartCoroutine(AnimatePanel(settingsCanvasGroup, false, animDuration));
        SetInactive(settingsUI);
        isSettingsOpen = false;
        settingsCoroutine = null;
    }

    private IEnumerator AnimatePanel(CanvasGroup cg, bool open, float duration)
    {
        if (cg == null) yield break;
        float elapsed = 0f;
        float startAlpha = cg.alpha;
        float endAlpha = open ? 1f : 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        while (elapsed < duration)
        {
            if (cg == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            cg.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }
        if (cg == null) yield break;
        cg.alpha = endAlpha;
        if (open && !IsResultScreenActive())
        {
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
    }

    public void OnClickContinue()
    {
        CloseMenu();
    }

    public void OnClickRestart()
    {
        StopPanelAnimations();
        Time.timeScale = 1f;
        if (BGMManager.Instance != null) BGMManager.Instance.ResumeBGM();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnClickExit()
    {
        StopPanelAnimations();
        Time.timeScale = 1f;
        if (BGMManager.Instance != null) BGMManager.Instance.ResumeBGM();
        SceneManager.LoadScene("Stage Select");
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
