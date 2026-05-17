using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MenuManager : MonoBehaviour
{
    public static MenuManager instance;

    [Header("메뉴 패널")]
    public GameObject menuPanel; // MenuPanel 오브젝트 연결
    public CanvasGroup menuCanvasGroup; // MenuPanel의 CanvasGroup
    public GameObject menuBackgroundPanel;

    [Header("패널 애니메이션 설정")]
    public float animDuration = 0.3f; // 등장/사라짐 시간

    private bool isMenuOpen = false;
    private Coroutine animCoroutine;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // 시작 시 패널 숨김
        if (menuPanel != null) menuPanel.SetActive(false);
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(false);
    }

    // Menu_Button On Click()에 연결
    public void OnClickMenuButton()
    {
        if (isMenuOpen) CloseMenu();
        else OpenMenu();
    }

    public void OpenMenu()
    {
        isMenuOpen = true;
        Time.timeScale = 0f;
        menuPanel.SetActive(true);
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(true);

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(AnimatePanel(true));
    }

    public void CloseMenu()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(AnimatePanel(false));
    }

    IEnumerator AnimatePanel(bool open)
    {
        float elapsed = 0f;
        float startAlpha = open ? 0f : 1f;
        float endAlpha = open ? 1f : 0f;

        menuCanvasGroup.interactable = false;
        menuCanvasGroup.blocksRaycasts = false;

        while (elapsed < animDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / animDuration);
            menuCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        menuCanvasGroup.alpha = endAlpha;

        if (open)
        {
            menuCanvasGroup.interactable = true;
            menuCanvasGroup.blocksRaycasts = true;
        }
        else
        {
            menuPanel.SetActive(false);
            if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(false);
            isMenuOpen = false;
            Time.timeScale = 1f;
        }
    }

    // 계속하기 버튼 On Click()에 연결
    public void OnClickContinue()
    {
        CloseMenu();
    }

    // 다시하기 버튼 On Click()에 연결
    public void OnClickRestart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 설정 버튼 On Click()에 연결 (추후 구현)
    public void OnClickSetting()
    {
        Debug.Log("[MenuManager] 설정 패널 미구현");
    }

    // 나가기 버튼 On Click()에 연결
    public void OnClickExit()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Stage Select");
    }
}