using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// VictoryScreen / DefeatScreen에 각각 부착합니다.
// 승패 판정은 GameManager + FinalBossLockbit에서 수행하며,
// 이 컴포넌트는 결과 수치 표시와 버튼 클릭만 처리합니다.
public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (비워두면 현재 씬 이름으로 자동 결정)")]
    public string nextSceneName = "";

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
        if (gm == null) return;

        string sceneName = SceneManager.GetActiveScene().name;

        // Stage 1, Stage 2, Stage 3
        if (stageText != null)
            stageText.text = "STAGE " + Mathf.Max(1, gm.currentStageID - 40000 + 1);

        if (stageTextInfo != null && DataManager.instance != null &&
            DataManager.instance.stageTable != null)
        {
            StageData data = DataManager.instance.stageTable.Find(x => x.ID == gm.currentStageID);
            if (data != null)
                stageTextInfo.text = data.Stage_Name;
        }

        float elapsed = gm.HasResultElapsedTime
            ? gm.LastResultElapsedTime
            : (WaveManager.Instance != null ? WaveManager.Instance.ElapsedTime : 0f);

        if (clearTimeText != null)
            clearTimeText.text = FormatTime(elapsed);

        if (reachWaveText != null)
            reachWaveText.text = $"{gm.currentWaveIndex} / {gm.totalWaves}";

        // GameManager.TriggerStageClear가 승리 UI 활성화 전에 기록을 저장합니다.
        if (bestTimeText != null)
        {
            string key = "BestTime_" + sceneName;
            float best = PlayerPrefs.GetFloat(key, 0f);
            bestTimeText.text = best > 0f ? FormatTime(best) : "--:--";
        }
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(Mathf.Max(0f, seconds));
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    // VictoryScreen의 다음 스테이지 버튼
    public void OnClickNextStage()
    {
        Time.timeScale = 1f;
        string targetScene = nextSceneName;

        if (string.IsNullOrWhiteSpace(targetScene))
        {
            string current = SceneManager.GetActiveScene().name;
            if (current.Contains("Stage 1") || current.Equals("Stage1", StringComparison.OrdinalIgnoreCase))
                targetScene = "Stage 2";
            else if (current.Contains("Stage 2") || current.Equals("Stage2", StringComparison.OrdinalIgnoreCase))
                targetScene = "Stage 3";
            else
                targetScene = "Stage Select";
        }

        Debug.Log($"[ResultScreenUI] 다음 스테이지로 이동: {targetScene}", this);
        LoadSceneWithLoading(targetScene);
    }

    // VictoryScreen / DefeatScreen의 다시하기 버튼
    public void OnClickRedo()
    {
        Debug.Log("[ResultScreenUI] 현재 스테이지 다시하기", this);
        Time.timeScale = 1f;

        if (GameManager.instance != null)
            GameManager.instance.ResetGameManager();
        if (WaveManager.Instance != null)
            WaveManager.Instance.StopAllCoroutines();

        LoadSceneWithLoading(SceneManager.GetActiveScene().name);
    }

    // VictoryScreen / DefeatScreen의 돌아가기 버튼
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
