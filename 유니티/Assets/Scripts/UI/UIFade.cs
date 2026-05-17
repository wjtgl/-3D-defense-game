using UnityEngine;
using System.Collections;

public class UIFade : MonoBehaviour
{
    [Header("페이드 대상 (CanvasGroup)")]
    public CanvasGroup gameTitle;
    public CanvasGroup startButton;
    public CanvasGroup exitButton;
    public CanvasGroup creditsButton; // Credits 버튼
    public CanvasGroup settingsButton; // Settings 버튼
    public CanvasGroup gameVersion; // 게임 버전 텍스트

    [Header("페이드 속도")]
    public float fadeSpeed = 3f;

    private Coroutine fadeCoroutine;

    // Settings 버튼 On Click()에 연결
    public void OnSettingsPanelOpen()
    {
        PlayFade(0f);
    }

    // Credits 버튼 On Click()에 연결
    public void OnCreditsPanelOpen()
    {
        PlayFade(0f);
    }

    // 설정/크레딧 닫기 버튼 On Click()에 연결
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
        CanvasGroup[] groups = { gameTitle, startButton, exitButton, creditsButton, settingsButton, gameVersion };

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
    }
}