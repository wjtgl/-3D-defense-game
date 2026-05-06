using UnityEngine;
using System.Collections;

// 설정 패널 열릴 때 주변 아이콘들을 페이드 인/아웃 처리하는 스크립트
// UIManager에 붙이고 Inspector에서 슬롯 연결하면 됨
public class SettingsFade : MonoBehaviour
{
    [Header("페이드 대상")]
    public CanvasGroup gameTitle;    // Game_Title
    public CanvasGroup startButton;  // Start
    public CanvasGroup exitButton;   // Exit
    public CanvasGroup updateLog;    // Update_Log

    [Header("Settings Icon")]
    // 패널 페이드 방지
    public UnityEngine.UI.Image settingsIcon; // Settings 오브젝트의 Image 컴포넌트

    [Header("Settings Button")]
    // 페이드시 아이콘 클릭 차단
    public UnityEngine.UI.Button settingsButton; // Settings 오브젝트의 Button 컴포넌트

    [Header("페이드 속도")]
    // 값이 클수록 빠름
    public float fadeSpeed = 3f;

    private Coroutine fadeCoroutine;

    // Settings 버튼 On Click() → SceneLoader.OnClickSettings 다음에 연결
    public void OnPanelOpen()
    {
        PlayFade(0f);
    }

    // 확인/닫기 버튼 On Click()에 추가 연결
    public void OnPanelClose()
    {
        PlayFade(1f);
    }

    void PlayFade(float target)
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeIcons(target));
    }

    IEnumerator FadeIcons(float target)
    {
        CanvasGroup[] groups = { gameTitle, startButton, exitButton, updateLog };

        while (true)
        {
            bool done = true;

            foreach (CanvasGroup group in groups)
            {
                if (group == null) continue;
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.deltaTime * fadeSpeed);
                group.interactable = group.alpha >= 1f;
                group.blocksRaycasts = group.alpha >= 1f;
                if (Mathf.Abs(group.alpha - target) > 0.01f) done = false;
            }

            if (settingsIcon != null)
            {
                Color c = settingsIcon.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * fadeSpeed);
                settingsIcon.color = c;
                if (Mathf.Abs(c.a - target) > 0.01f) done = false;
            }

            if (settingsButton != null)
                settingsButton.interactable = target >= 1f;

            if (done) break;
            yield return null;
        }

        // 페이드 완료 후 최종 상태 강제 고정
        foreach (CanvasGroup group in groups)
        {
            if (group == null) continue;
            group.alpha = target;
            group.interactable = target >= 1f;
            group.blocksRaycasts = target >= 1f;
        }

        if (settingsIcon != null)
        {
            Color c = settingsIcon.color;
            c.a = target;
            settingsIcon.color = c;
        }

        if (settingsButton != null)
            settingsButton.interactable = target >= 1f;
    }
}