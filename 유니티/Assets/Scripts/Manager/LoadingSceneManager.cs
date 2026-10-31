using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class LoadingSceneManager : MonoBehaviour
{
    [Header("UI 슬라이더 & 텍스트 연결")]
    public Slider loadingSlider;         // 방금 세팅한 슬라이더 연결
    public TextMeshProUGUI progressText; // "LOADING... XX%" 텍스트 연결

    [Header("로딩 연출 속도")]
    public float fakeLoadingSpeed = 1.2f; // 게이지가 부드럽게 차오르는 속도 보정

    void Start()
    {
        // 스테이지 선택창이나 결과창에서 저장해 둔 다음에 진입할 씬 이름을 가져옴 (기본값: Stage 1)
        string targetScene = PlayerPrefs.GetString("TargetScene", "Stage 1");

        StartCoroutine(LoadSceneAsyncProcess(targetScene));
    }

    IEnumerator LoadSceneAsyncProcess(string sceneName)
    {
        yield return null;

        // 비동기로 씬 백그라운드 로드 시작
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false; // 90%에서 로딩을 잠시 멈추고 연출 대기

        float displayProgress = 0f;

        while (!operation.isDone)
        {
            yield return null;

            // 유니티 자체 로딩 진행도는 0.0 ~ 0.9 사이
            float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);

            // 슬라이더 바가 툭툭 끊기지 않고 부드럽게 스르륵 차오르도록 보간
            displayProgress = Mathf.MoveTowards(displayProgress, targetProgress, Time.deltaTime * fakeLoadingSpeed);

            if (loadingSlider != null)
                loadingSlider.value = displayProgress;

            if (progressText != null)
                progressText.text = $"LOADING... {(int)(displayProgress * 100)}%";

            // 로딩이 거의 끝났고(99%), 바도 가득 찼을 때 실제 씬 전환 허용
            if (operation.progress >= 0.9f && displayProgress >= 0.95f)
            {
                if (loadingSlider != null) loadingSlider.value = 1f;
                if (progressText != null) progressText.text = "LOADING... 100%";

                yield return new WaitForSeconds(0.4f); // 꽉 찬 뒤 0.4초 연출 대기
                operation.allowSceneActivation = true;
            }
        }
    }
}