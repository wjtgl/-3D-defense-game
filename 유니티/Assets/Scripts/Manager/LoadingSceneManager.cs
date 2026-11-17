using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class LoadingSceneManager : MonoBehaviour
{
    [Header("UI 슬라이더 & 텍스트 연결")]
    public Slider loadingSlider;
    public TextMeshProUGUI progressText;

    [Header("로딩 연출 속도")]
    [Min(0.01f)]
    public float fakeLoadingSpeed = 1.2f;

    private void Start()
    {
        // 승리 화면에서 정지한 시간을 복구합니다.
        Time.timeScale = 1f;

        if (loadingSlider != null)
        {
            loadingSlider.minValue = 0f;
            loadingSlider.maxValue = 1f;
            loadingSlider.wholeNumbers = false;
        }

        SetProgress(0f);

        string targetScene = PlayerPrefs
            .GetString("TargetScene", "Stage 1")
            .Trim();

        if (string.IsNullOrEmpty(targetScene))
        {
            ShowError("TargetScene에 목적지 씬 이름이 없습니다.");
            return;
        }

        if (targetScene == SceneManager.GetActiveScene().name)
        {
            ShowError(
                "목적지가 현재 로딩 씬으로 지정되어 있습니다: "
                + targetScene
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            ShowError(
                $"'{targetScene}' 씬을 불러올 수 없습니다. " +
                "씬 이름과 Build Profiles의 Scene List 등록 및 " +
                "체크 상태를 확인하세요."
            );
            return;
        }

        Debug.Log($"[Loading] 목적지: '{targetScene}'", this);

        StartCoroutine(LoadSceneAsyncProcess(targetScene));
    }

    private IEnumerator LoadSceneAsyncProcess(string sceneName)
    {
        yield return null;

        AsyncOperation operation;

        try
        {
            operation = SceneManager.LoadSceneAsync(
                sceneName,
                LoadSceneMode.Single
            );
        }
        catch (System.Exception exception)
        {
            ShowError(
                $"'{sceneName}' 로드 시작 실패: {exception.Message}"
            );
            yield break;
        }

        if (operation == null)
        {
            ShowError(
                $"'{sceneName}'의 로딩 작업이 생성되지 않았습니다."
            );
            yield break;
        }

        operation.allowSceneActivation = false;

        float displayProgress = 0f;

        while (operation.progress < 0.9f || displayProgress < 1f)
        {
            float targetProgress =
                Mathf.Clamp01(operation.progress / 0.9f);

            // 게임 시간 정지 여부와 관계없이 진행합니다.
            displayProgress = Mathf.MoveTowards(
                displayProgress,
                targetProgress,
                Time.unscaledDeltaTime *
                Mathf.Max(0.01f, fakeLoadingSpeed)
            );

            SetProgress(displayProgress);

            yield return null;
        }

        SetProgress(1f);

        yield return new WaitForSecondsRealtime(0.4f);

        Debug.Log(
            $"[Loading] 씬 전환 허용: '{sceneName}'",
            this
        );

        operation.allowSceneActivation = true;

        yield return operation;
    }

    private void SetProgress(float progress)
    {
        if (loadingSlider != null)
            loadingSlider.value = progress;

        if (progressText != null)
        {
            progressText.text =
                $"LOADING... {Mathf.FloorToInt(progress * 100f)}%";
        }
    }

    private void ShowError(string message)
    {
        Debug.LogError("[Loading] " + message, this);

        if (progressText != null)
            progressText.text = "LOADING ERROR";
    }
}