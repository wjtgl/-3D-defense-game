using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

// 정의 : 기지 HP바, 웨이브 카운트, 타이머를 실시간으로 표시하는 UI 스크립트
// BaseHPBar 오브젝트에 붙이고 Inspector에서 슬롯 연결
public class BaseHPBarUI : MonoBehaviour
{
    [Header("HP 바")]
    public Image hpFill;
    public TextMeshProUGUI hpText;

    [Header("웨이브 정보")]
    public TextMeshProUGUI waveText;

    [Header("타이머")]
    public TextMeshProUGUI timerText;

    [Header("결과 화면")]
    public GameObject defeatScreen;

    [Header("HP 바 색상")]
    public Color highHPColor = new Color(0.2f, 1f, 0.2f, 1f);
    public Color midHPColor = new Color(1f, 0.85f, 0f, 1f);
    public Color lowHPColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Header("인터미션 타이머 펀치 설정")]
    public float punchScaleMax = 1.6f;      // 최대로 커지는 배율
    public float punchDuration = 0.35f;     // 커졌다 돌아오는 시간
    public Color punchColor = new Color(1f, 0.4f, 0.1f, 1f); // 펀치 시 텍스트 색상

    private float currentTimerValue = 0f;
    private bool defeatTriggered = false;
    private Vector3 timerOriginalScale;
    private Color timerOriginalColor;
    private Coroutine punchCoroutine;

    void Start()
    {
        if (defeatScreen != null) defeatScreen.SetActive(false);

        // 타이머 텍스트 원본 스케일/색상 저장
        if (timerText != null)
        {
            timerOriginalScale = timerText.transform.localScale;
            timerOriginalColor = timerText.color;
        }
    }

    void Update()
    {
        UpdateHPBar();
        UpdateWaveText();
        UpdateTimerText();
        CheckDefeat();
    }

    void UpdateHPBar()
    {
        if (GameManager.instance == null) return;

        int current = GameManager.instance.currentBaseHP;
        int max = GameManager.instance.maxBaseHP;
        if (max <= 0) return;

        float ratio = (float)current / max;

        if (hpFill != null)
        {
            hpFill.fillAmount = ratio;
            if (ratio > 0.6f)
                hpFill.color = Color.Lerp(midHPColor, highHPColor, (ratio - 0.6f) / 0.4f);
            else if (ratio > 0.3f)
                hpFill.color = Color.Lerp(lowHPColor, midHPColor, (ratio - 0.3f) / 0.3f);
            else
                hpFill.color = lowHPColor;
        }

        if (hpText != null)
            hpText.text = $"{current:N0} / {max:N0}";
    }

    void UpdateWaveText()
    {
        if (waveText == null || GameManager.instance == null) return;
        int current = GameManager.instance.currentWaveIndex;
        int total = GameManager.instance.totalWaves;
        waveText.text = $"{current} / {total}";
    }

    void UpdateTimerText()
    {
        if (timerText == null) return;
        int totalSeconds = Mathf.FloorToInt(currentTimerValue);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    // WaveManager에서 호출 - 남은 시간 전달
    public void SetTimer(float remainingTime)
    {
        currentTimerValue = Mathf.Max(0f, remainingTime);
    }

    // WaveManager에서 호출 - 인터미션 카운트다운 펀치 효과
    public void PlayTimerPunch()
    {
        if (timerText == null) return;
        if (punchCoroutine != null) StopCoroutine(punchCoroutine);
        punchCoroutine = StartCoroutine(PunchCoroutine());
    }

    IEnumerator PunchCoroutine()
    {
        if (timerText == null) yield break;

        float halfDuration = punchDuration * 0.5f;

        // 색상 변경
        timerText.color = punchColor;

        // 커지는 구간
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            float scale = Mathf.Lerp(1f, punchScaleMax, t);
            timerText.transform.localScale = timerOriginalScale * scale;
            yield return null;
        }

        // 줄어드는 구간
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            float scale = Mathf.Lerp(punchScaleMax, 1f, t);
            timerText.transform.localScale = timerOriginalScale * scale;
            yield return null;
        }

        // 원복
        timerText.transform.localScale = timerOriginalScale;
        timerText.color = timerOriginalColor;
    }

    void CheckDefeat()
    {
        if (defeatTriggered) return;
        if (GameManager.instance == null) return;

        if (GameManager.instance.currentBaseHP <= 0 && GameManager.instance.isGameOver)
        {
            defeatTriggered = true;
            if (defeatScreen != null) defeatScreen.SetActive(true);
        }
    }
}