using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// 정의 : 승리/패배 결과 화면의 버튼 기능 및 기록 표시 스크립트
// VictoryScreen과 DefeatScreen 각각에 붙임
public class ResultScreenUI : MonoBehaviour
{
    [Header("다음 스테이지 설정 (승리 화면 전용)")]
    public string nextSceneName = "";

    [Header("스테이지 정보 텍스트")]
    public TextMeshProUGUI stageText;       // "STAGE 1"
    public TextMeshProUGUI stageTextInfo;   // "SIGNAL GATE"

    [Header("기록 텍스트")]
    public TextMeshProUGUI clearTimeText;   // 현재 기록 (클리어 시간)
    public TextMeshProUGUI reachWaveText;   // 도달 웨이브 (n/6)
    public TextMeshProUGUI bestTimeText;    // 최고 기록

    void OnEnable()
    {
        // 화면이 활성화될 때 기록 갱신
        RefreshResultUI();
    }

    void RefreshResultUI()
    {
        if (GameManager.instance == null) return;

        string sceneName = SceneManager.GetActiveScene().name;

        // 스테이지 텍스트
        if (stageText != null)
        {

        }
            stageText.text = sceneName.ToUpper();

        /*// 스테이지 이름 (CSV에서 가져오기)
        if (stageTextInfo != null && DataManager.instance != null)
        {
            StageData data = DataManager.instance.stageTable.Find(x => x.ID == GameManager.instance.currentStageID);
            if (data != null) stageTextInfo.text = data.Stage_Name;
        }*/

        // 현재 기록 (WaveManager에서 경과 시간 가져오기)
        float elapsed = WaveManager.Instance != null ? WaveManager.Instance.ElapsedTime : 0f;
        if (clearTimeText != null)
            clearTimeText.text = FormatTime(elapsed);

        // 도달 웨이브
        if (reachWaveText != null)
        {
            int current = GameManager.instance.currentWaveIndex;
            int total = GameManager.instance.totalWaves;
            reachWaveText.text = $"{current} / {total}";
        }

        // 최고 기록 (PlayerPrefs)
        if (bestTimeText != null)
        {
            string key = $"BestTime_{sceneName}";
            float best = PlayerPrefs.GetFloat(key, 0f);
            bestTimeText.text = best > 0f ? FormatTime(best) : "--:--";
        }
    }

    // 초 → MM:SS 형식 변환
    string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return $"{m:00}:{s:00}";
    }

    // ── 버튼 On Click()에 연결 ──

    // VSNextStage → 다음 스테이지
    public void OnClickNextStage()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("[ResultScreenUI] 다음 스테이지 씬 이름이 비어있습니다.");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    // VSRedo → 현재 스테이지 다시하기
    public void OnClickRedo()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // VSReturn → Stage Select로 이동
    public void OnClickReturn()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Stage Select");
    }
}