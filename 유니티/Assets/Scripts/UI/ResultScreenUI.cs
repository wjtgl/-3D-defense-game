using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// VictoryScreen / DefeatScreen에 각각 부착합니다.
public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (비워두면 현재 씬 이름으로 자동 결정)")]
    public string nextSceneName = "";

    [Header("맵 표시 이름")]
    [Tooltip("우측 상단에 표시할 실제 맵 이름. 비워두면 기존 CSV의 Stage_Name을 사용합니다.")]
    public string mapDisplayName = "";

    [Header("스테이지 정보 텍스트")]
    public TextMeshProUGUI stageText;
    public TextMeshProUGUI stageTextInfo;

    [Header("기록 텍스트")]
    public TextMeshProUGUI clearTimeText;
    public TextMeshProUGUI reachWaveText;
    public TextMeshProUGUI bestTimeText;

    private void OnEnable()
    {
        RefreshResultUI();
    }

    public void RefreshResultUI()
    {
        GameManager gm = GameManager.instance;
        if (gm == null)
            return;

        string sceneName = SceneManager.GetActiveScene().name;

        // 좌측 상단: 스테이지 번호
        if (stageText != null)
        {
            int stageNumber = Mathf.Max(
                1,
                gm.currentStageID - 40000 + 1
            );

            stageText.text = $"STAGE {stageNumber}";
        }

        // 우측 상단: 실제 맵 이름
        RefreshMapName(gm.currentStageID);

        float elapsed = gm.HasResultElapsedTime
            ? gm.LastResultElapsedTime
            : (WaveManager.Instance != null
                ? WaveManager.Instance.ElapsedTime
                : 0f);

        if (clearTimeText != null)
            clearTimeText.text = FormatTime(elapsed);

        if (reachWaveText != null)
        {
            reachWaveText.text =
                $"{gm.currentWaveIndex} / {gm.totalWaves}";
        }

        if (bestTimeText != null)
        {
            string key = "BestTime_" + sceneName;
            float best = PlayerPrefs.GetFloat(key, 0f);

            bestTimeText.text = best > 0f
                ? FormatTime(best)
                : "--:--";
        }
    }

    private void RefreshMapName(int stageID)
    {
        if (stageTextInfo == null)
            return;

        // Inspector에 입력한 이름을 가장 우선합니다.
        if (!string.IsNullOrWhiteSpace(mapDisplayName))
        {
            stageTextInfo.text = mapDisplayName.Trim();
            return;
        }

        // 별도 이름이 없으면 기존 CSV 표시 방식을 유지합니다.
        if (DataManager.instance == null ||
            DataManager.instance.stageTable == null)
        {
            return;
        }

        StageData data = DataManager.instance.stageTable.Find(
            x => x.ID == stageID
        );

        if (data != null &&
            !string.IsNullOrWhiteSpace(data.Stage_Name))
        {
            stageTextInfo.text = data.Stage_Name;
        }
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(
            Mathf.Max(0f, seconds)
        );

        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    public void OnClickNextStage()
    {
        Time.timeScale = 1f;
        string targetScene = nextSceneName;

        if (string.IsNullOrWhiteSpace(targetScene))
        {
            string current = SceneManager.GetActiveScene().name;

            if (current.Contains("Stage 1") ||
                current.Equals(
                    "Stage1",
                    StringComparison.OrdinalIgnoreCase))
            {
                targetScene = "Stage 2";
            }
            else if (current.Contains("Stage 2") ||
                     current.Equals(
                         "Stage2",
                         StringComparison.OrdinalIgnoreCase))
            {
                targetScene = "Stage 3";
            }
            else
            {
                targetScene = "Stage Select";
            }
        }

        Debug.Log(
            $"[ResultScreenUI] 다음 스테이지로 이동: {targetScene}",
            this
        );

        LoadSceneWithLoading(targetScene);
    }

    public void OnClickRedo()
    {
        Debug.Log(
            "[ResultScreenUI] 현재 스테이지 다시하기",
            this
        );

        Time.timeScale = 1f;

        if (GameManager.instance != null)
            GameManager.instance.ResetGameManager();

        if (WaveManager.Instance != null)
            WaveManager.Instance.StopAllCoroutines();

        LoadSceneWithLoading(
            SceneManager.GetActiveScene().name
        );
    }

    public void OnClickReturn()
    {
        Time.timeScale = 1f;
        LoadSceneWithLoading("Stage Select");
    }

    private void LoadSceneWithLoading(string targetSceneName)
    {
        PlayerPrefs.SetString("TargetScene", targetSceneName);
        PlayerPrefs.Save();

        SceneManager.LoadScene("Loading scene");
    }
}