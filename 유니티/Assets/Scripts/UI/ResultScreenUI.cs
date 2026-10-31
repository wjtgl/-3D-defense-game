using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// 정의 : 승리/패배 결과 화면의 버튼 기능(로딩 씬 연동 포함) 및 기록 표시 스크립트
// VictoryScreen과 DefeatScreen 각각에 붙임
public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (비워두면 씬 이름 기준으로 자동 이동)")]
    public string nextSceneName = "";

    [Header("스테이지 정보 텍스트")]
    public TextMeshProUGUI stageText;
    public TextMeshProUGUI stageTextInfo;

    [Header("기록 텍스트")]
    public TextMeshProUGUI clearTimeText;   // 현재 기록 (클리어 시간)
    public TextMeshProUGUI reachWaveText;   // 도달 웨이브 (n/6)
    public TextMeshProUGUI bestTimeText;    // 최고 기록

    // 화면이 활성화될 때 기록 자동 갱신
    void OnEnable() => RefreshResultUI();

    void RefreshResultUI()
    {
        if (GameManager.instance == null) return;

        string sceneName = SceneManager.GetActiveScene().name;

        // CSV 테이블에서 현재 스테이지 이름 가져오기
        if (stageTextInfo != null && DataManager.instance != null)
        {
            StageData data = DataManager.instance.stageTable.Find(x => x.ID == GameManager.instance.currentStageID);
            if (data != null) stageTextInfo.text = data.Stage_Name;
        }

        // WaveManager에서 경과 시간 가져와서 MM:SS 형식으로 표시
        float elapsed = WaveManager.Instance != null ? WaveManager.Instance.ElapsedTime : 0f;
        if (clearTimeText != null) clearTimeText.text = FormatTime(elapsed);

        // 도달 웨이브 표시 (현재 웨이브 / 전체 웨이브)
        if (reachWaveText != null)
        {
            int current = GameManager.instance.currentWaveIndex;
            int total = GameManager.instance.totalWaves;
            reachWaveText.text = $"{current} / {total}";
        }

        // PlayerPrefs에서 최고 기록 불러오기
        if (bestTimeText != null)
        {
            string key = $"BestTime_{sceneName}";
            float best = PlayerPrefs.GetFloat(key, 0f);
            bestTimeText.text = best > 0f ? FormatTime(best) : "--:--";
        }
    }

    // 초 단위 시간을 MM:SS 형식으로 변환
    string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m:00}:{s:00}";
    }

    // ── 버튼 OnClick()에 연결 (로딩 씬 연동 적용 완료) ──

    // 1. 다음 스테이지로 이동 (승리 화면 전용 - 자동 씬 이름 계산 탑재)
    public void OnClickNextStage()
    {
        Time.timeScale = 1f;

        string targetScene = nextSceneName;

        // ★ 인스펙터의 nextSceneName이 비어있을 경우 현재 씬 이름 기준으로 자동 판단
        if (string.IsNullOrEmpty(targetScene))
        {
            string currentScene = SceneManager.GetActiveScene().name;

            if (currentScene.Contains("Stage 1") || currentScene.Equals("Stage1"))
            {
                targetScene = "Stage 2";
            }
            else if (currentScene.Contains("Stage 2") || currentScene.Equals("Stage2"))
            {
                targetScene = "Stage 3";
            }
            else
            {
                targetScene = "Stage Select";
            }
        }

        Debug.Log($"<color=cyan><b>[ResultScreenUI]</b></color> 다음 스테이지({targetScene})로 이동합니다.");
        LoadSceneWithLoading(targetScene);
    }

    // 2. 현재 스테이지 다시하기
    public void OnClickRedo()
    {
        Debug.Log("<color=cyan><b>[다시하기 시작]</b></color>");
        Time.timeScale = 1f;

        // GameManager 상태 초기화
        if (GameManager.instance != null) GameManager.instance.ResetGameManager();
        if (WaveManager.Instance != null) WaveManager.Instance.StopAllCoroutines();

        string currentSceneName = SceneManager.GetActiveScene().name;
        LoadSceneWithLoading(currentSceneName);
    }

    // 3. Stage Select 화면으로 돌아가기
    public void OnClickReturn()
    {
        Time.timeScale = 1f;

        LoadSceneWithLoading("Stage Select");
    }

    // 공통: 타겟 씬 이름을 PlayerPrefs에 저장한 뒤 로딩 씬("Loading scene")으로 진입
    private void LoadSceneWithLoading(string targetSceneName)
    {
        PlayerPrefs.SetString("TargetScene", targetSceneName);
        PlayerPrefs.Save();

        SceneManager.LoadScene("Loading scene");
    }
}