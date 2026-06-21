using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// 정의 : 승리/패배 결과 화면의 버튼 기능 및 기록 표시 스크립트
// VictoryScreen과 DefeatScreen 각각에 붙임
public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (VictoryScreen 승리 화면 전용)")]
    public string nextSceneName = "";

    [Header("스테이지 정보 텍스트")]
    // Inspector에서 직접 텍스트를 설정 (예: SIGNAL GATE)
    // 코드에서 덮어쓰지 않으므로 설정한 값이 그대로 유지됨
    public TextMeshProUGUI stageText;
    // CSV Stage_Name 컬럼에서 가져온 스테이지 이름 표시용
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

        // stageText는 Inspector에서 설정한 값 그대로 유지
        // (씬 이름으로 덮어쓰지 않음)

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
        // 기록이 없으면 "--:--" 표시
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

    // ── 버튼 OnClick()에 연결 ──

    // 다음 스테이지로 이동 (승리 화면 전용)
    public void OnClickNextStage()
    {
        if (string.IsNullOrEmpty(nextSceneName)) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    // 현재 스테이지 다시하기
    public void OnClickRedo()
    {
        Debug.Log("<color=cyan><b>[다시하기 시작]</b></color>");
        Time.timeScale = 1f;

        // GameManager 상태 초기화 후 씬 재로드
        if (GameManager.instance != null) GameManager.instance.ResetGameManager();
        if (WaveManager.Instance != null) WaveManager.Instance.StopAllCoroutines();

        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }

    // Stage Select 화면으로 돌아가기
    public void OnClickReturn()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Stage Select");
    }
}