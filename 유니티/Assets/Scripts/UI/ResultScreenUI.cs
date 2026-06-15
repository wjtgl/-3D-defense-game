using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (VictoryScreen 승리 화면 전용)")]
    public string nextSceneName = "";

    [Header("스테이지 정보 텍스트")]
    public TextMeshProUGUI stageText;
    public TextMeshProUGUI stageTextInfo;

    [Header("기록 텍스트")]
    public TextMeshProUGUI clearTimeText;
    public TextMeshProUGUI reachWaveText;
    public TextMeshProUGUI bestTimeText;

    void OnEnable() => RefreshResultUI();

    void RefreshResultUI()
    {
        if (GameManager.instance == null) return;
        string sceneName = SceneManager.GetActiveScene().name;

        if (stageText != null) stageText.text = sceneName.ToUpper();

        if (stageTextInfo != null && DataManager.instance != null)
        {
            StageData data = DataManager.instance.stageTable.Find(x => x.ID == GameManager.instance.currentStageID);
            if (data != null) stageTextInfo.text = data.Stage_Name;
        }

        float elapsed = WaveManager.Instance != null ? WaveManager.Instance.ElapsedTime : 0f;
        if (clearTimeText != null) clearTimeText.text = FormatTime(elapsed);

        if (reachWaveText != null)
        {
            int current = GameManager.instance.currentWaveIndex;
            int total = GameManager.instance.totalWaves;
            reachWaveText.text = $"{current} / {total}";
        }

        if (bestTimeText != null)
        {
            string key = $"BestTime_{sceneName}";
            float best = PlayerPrefs.GetFloat(key, 0f);
            bestTimeText.text = best > 0f ? FormatTime(best) : "--:--";
        }
    }

    string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m:00}:{s:00}";
    }

    public void OnClickNextStage()
    {
        if (string.IsNullOrEmpty(nextSceneName)) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    public void OnClickRedo()
    {
        Debug.Log("<color=cyan><b>[다시하기 시작]</b></color>");
        Time.timeScale = 1f;

        if (GameManager.instance != null) GameManager.instance.ResetGameManager();
        if (WaveManager.Instance != null) WaveManager.Instance.StopAllCoroutines();

        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }

    public void OnClickReturn()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Stage Select");
    }
}