using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class BossUIController : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private Image hpGauge;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text bossNameText;

    [Header("등장 연출")]
    [Tooltip("에디터에 배치된 위치가 등장 완료 위치입니다.")]
    [SerializeField, Min(0f)]
    private float slideDistance = 250f;

    [SerializeField, Min(0.01f)]
    private float slideDuration = 0.6f;

    [Header("보스 자동 연결")]
    [SerializeField, Min(0.1f)]
    private float searchInterval = 0.25f;

    [Header("디버그")]
    [SerializeField] private bool showDebugLog = true;

    [SerializeField] private Enemy targetBoss;
    [SerializeField] private bool visible;

    private RectTransform panel;
    private CanvasGroup canvasGroup;

    private Vector2 visiblePosition;
    private Vector2 hiddenPosition;

    private Coroutine entranceRoutine;
    private bool initialized;
    private float nextSearchTime;

    private void Awake()
    {
        Initialize();
        HideBoss();

        if (hpGauge == null ||
            hpText == null ||
            bossNameText == null)
        {
            Debug.LogError(
                "[BossUI] Inspector의 Hp Gauge, Hp Text, " +
                "Boss Name Text 연결을 확인하세요.",
                this
            );
        }
    }

    private void Initialize()
    {
        if (initialized)
            return;

        panel = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        visiblePosition = panel.anchoredPosition;
        hiddenPosition =
            visiblePosition + Vector2.down * slideDistance;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (hpGauge != null)
        {
            hpGauge.type = Image.Type.Filled;
            hpGauge.fillMethod = Image.FillMethod.Horizontal;
            hpGauge.fillOrigin = (int)Image.OriginHorizontal.Left;
            hpGauge.fillAmount = 1f;
        }

        initialized = true;
    }

    private bool IsResultScreenActive()
    {
        return GameManager.instance != null &&
               GameManager.instance.isGameOver;
    }

    private bool IsDisplayTarget(Enemy boss)
    {
        if (boss == null ||
            boss.gameObject.scene != gameObject.scene ||
            !boss.isActiveAndEnabled ||
            boss.maxHealth <= 0f ||
            boss.health <= 0f ||
            boss.IsDeadCheck())
        {
            return false;
        }

        string sceneName = gameObject.scene.name;

        bool stage2 =
            sceneName.Contains("Stage 2") ||
            sceneName.Contains("Stage2");

        bool stage3 =
            sceneName.Contains("Stage 3") ||
            sceneName.Contains("Stage3");

        if (stage3)
        {
            // Stage 3의 MALLOX는 표시하지 않음
            return boss.enemyID == 20052;
        }

        if (stage2)
        {
            GameManager gm = GameManager.instance;

            return boss.enemyID == 20051 &&
                   gm != null &&
                   gm.currentWaveIndex == 9;
        }

        return false;
    }

    private void LateUpdate()
    {
        if (IsResultScreenActive())
        {
            if (visible)
                HideBoss();

            return;
        }

        if (visible)
        {
            if (!IsDisplayTarget(targetBoss))
            {
                HideBoss();
            }
            else
            {
                RefreshHealth();

                // 다른 처리로 Alpha가 변경된 경우 표시 상태 복구
                canvasGroup.alpha = 1f;
                return;
            }
        }

        if (Time.unscaledTime < nextSearchTime)
            return;

        nextSearchTime =
            Time.unscaledTime + Mathf.Max(0.1f, searchInterval);

        FindAndBindBoss();
    }

    private void FindAndBindBoss()
    {
        Enemy[] enemies =
            FindObjectsByType<Enemy>(
                FindObjectsSortMode.None
            );

        foreach (Enemy enemy in enemies)
        {
            if (!IsDisplayTarget(enemy))
                continue;

            if (TryShowBoss(enemy))
                return;
        }
    }

    public bool TryShowBoss(Enemy boss)
    {
        Initialize();

        if (!isActiveAndEnabled ||
            IsResultScreenActive() ||
            !IsDisplayTarget(boss))
        {
            return false;
        }

        if (visible && targetBoss == boss)
            return true;

        // 현재 연결된 살아 있는 보스를 임의로 교체하지 않음
        if (visible && IsDisplayTarget(targetBoss))
            return false;

        StopEntrance();

        targetBoss = boss;
        visible = true;

        if (bossNameText != null)
        {
            bossNameText.text =
                boss.enemyID == 20051 ? "MALLOX" : "LOCKBIT";
        }

        RefreshHealth();

        panel.anchoredPosition = hiddenPosition;
        canvasGroup.alpha = 1f;

        entranceRoutine = StartCoroutine(PlayEntrance());

        if (showDebugLog)
        {
            Debug.Log(
                $"[BossUI] 표시 성공: ID={boss.enemyID}, " +
                $"HP={boss.health}/{boss.maxHealth}, " +
                $"최종 UI 위치={visiblePosition}",
                this
            );
        }

        return true;
    }

    private void RefreshHealth()
    {
        if (targetBoss == null)
            return;

        float maxHP = Mathf.Max(1f, targetBoss.maxHealth);
        float currentHP =
            Mathf.Clamp(targetBoss.health, 0f, maxHP);

        if (hpGauge != null)
            hpGauge.fillAmount = currentHP / maxHP;

        if (hpText != null)
        {
            hpText.text =
                $"HP : {Mathf.CeilToInt(currentHP):N0}";
        }
    }

    private IEnumerator PlayEntrance()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, slideDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);

            panel.anchoredPosition =
                Vector2.LerpUnclamped(
                    hiddenPosition,
                    visiblePosition,
                    easedT
                );

            yield return null;
        }

        panel.anchoredPosition = visiblePosition;
        entranceRoutine = null;
    }

    private void StopEntrance()
    {
        if (entranceRoutine == null)
            return;

        StopCoroutine(entranceRoutine);
        entranceRoutine = null;
    }

    public void HideBoss()
    {
        StopEntrance();

        targetBoss = null;
        visible = false;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        if (panel != null)
            panel.anchoredPosition = hiddenPosition;
    }

    public void ReleaseBoss(Enemy boss)
    {
        if (targetBoss == boss)
            HideBoss();
    }

    private void OnDisable()
    {
        HideBoss();
    }
}