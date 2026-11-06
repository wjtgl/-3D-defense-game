using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class TowerInterface : MonoBehaviour
{
    public static TowerInterface Instance;

    [Header("UI 텍스트 연결")]
    public TextMeshProUGUI damageText;
    public TextMeshProUGUI attackSpeedText;
    public TextMeshProUGUI rangeText;
    public TextMeshProUGUI sellPriceText;
    public TextMeshProUGUI upgradeCostText;

    [Header("레벨 텍스트")]
    public TextMeshProUGUI levelText;

    [Header("레벨 바 (lv1bar, lv2bar, lv3bar)")]
    public Image lv1bar;
    public Image lv2bar;
    public Image lv3bar;

    [Header("레벨 바 색상")]
    public Color barInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    public Color lv1Color = new Color(1f, 0.2f, 0.2f, 1f);
    public Color lv2Color = new Color(1f, 0.85f, 0f, 1f);
    public Color lv3Color = new Color(0.2f, 1f, 0.2f, 1f);

    [Header("타워 아이콘 (TowerIcons)")]
    public GameObject[] towerIcons;

    [Header("설명창 텍스트")]
    public TextMeshProUGUI purgeLv1Desc;
    public TextMeshProUGUI purgeLv2Desc;
    public TextMeshProUGUI purgeLv3Desc;
    public TextMeshProUGUI qpLv1Desc;
    public TextMeshProUGUI qpLv2Desc;
    public TextMeshProUGUI qpLv3Desc;
    public TextMeshProUGUI interruptLv1Desc;
    public TextMeshProUGUI interruptLv2Desc;
    public TextMeshProUGUI interruptLv3Desc;

    [Header("바깥 클릭 감지용 투명 버튼")]
    public Button backdropButton;

    [Header("업그레이드 버튼 (UI 연동용)")]
    public Button upgradeButton;

    private static readonly string[,] descTexts = new string[3, 3]
    {
        { "LVL 1 퍼지", "LVL 2 퍼지", "LVL 3 퍼지" },
        { "LVL 1 퀀텀 필", "LVL 2 퀀텀 필", "LVL 3 퀀텀 필" },
        { "LVL 1 인터럽트", "LVL 2 인터럽트", "LVL 3 인터럽트" }
    };

    private Turret currentTurret;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        AutoRebind();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CloseUI();
        AutoRebind();
    }

    public void AutoRebind()
    {
        Instance = this;
        currentTurret = null;

        if (backdropButton == null)
        {
            GameObject btnObj = GameObject.Find("BackdropButton");
            if (btnObj != null) backdropButton = btnObj.GetComponent<Button>();
        }

        if (backdropButton != null)
        {
            backdropButton.onClick.RemoveAllListeners();
            backdropButton.onClick.AddListener(CloseUI);
        }

        if (upgradeButton == null)
        {
            GameObject upBtnObj = GameObject.Find("UpgradeButton");
            if (upBtnObj != null) upgradeButton = upBtnObj.GetComponent<Button>();
        }

        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(OnClick_Upgrade);
        }
    }

    void Start()
    {
        AutoRebind();

        // ★ 첫 클릭 버그 원인 해결: 오브젝트를 끄는 대신 초기화만 수행하고 
        // 화면에 안 보이게 하려면 CanvasGroup을 쓰거나 패널 내부만 비활성화합니다.
        // 여기서는 확실하게 첫 클릭이 안 씹히도록 초기 상태만 세팅합니다.
        currentTurret = null;
        if (backdropButton != null)
            backdropButton.interactable = false;
    }

    public void OpenUI(Turret turret)
    {
        if (turret == null) return;

        currentTurret = turret;

        if (TurretControlSystem.instance != null)
            TurretControlSystem.instance.selectedTurret = turret;

        RefreshUI();

        // 팝업 패널 활성화 보장
        if (gameObject != null && !gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (backdropButton != null)
        {
            backdropButton.interactable = false;
            StartCoroutine(EnableBackdropNextFrame());
        }
    }

    IEnumerator EnableBackdropNextFrame()
    {
        yield return new WaitUntil(() => Input.GetMouseButtonUp(0));
        yield return null;
        if (backdropButton != null)
            backdropButton.interactable = true;
    }

    public void CloseUI()
    {
        if (currentTurret != null)
        {
            currentTurret.Deselect();
            currentTurret = null;
        }

        // 전체 오브젝트를 꺼서 생기는 씹힘을 방지하기 위해 
        // UI가 꺼질 때 캔버스 그룹 알파를 0으로 하거나 패널 내부 요소만 끄는 방식을 권장합니다.
        // 기존 방식대로 하되 첫 클릭 지연을 없애려면 아래와 같이 유지합니다.
        if (gameObject != null && gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }

        if (backdropButton != null)
            backdropButton.interactable = false;
    }

    public void OnClick_Upgrade()
    {
        if (currentTurret == null) return;

        if (TurretControlSystem.instance != null)
        {
            TurretControlSystem.instance.UpgradeStepByStep();
        }

        RefreshUI();
    }

    public void OnClick_Sell()
    {
        if (TurretControlSystem.instance != null)
        {
            TurretControlSystem.instance.SellSelected();
        }
    }

    void RefreshUI()
    {
        if (currentTurret == null || DataManager.instance == null) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data == null) return;

        if (damageText != null) damageText.text = data.Damage.ToString();
        if (attackSpeedText != null) attackSpeedText.text = data.Attack_Speed.ToString("F2");
        if (rangeText != null) rangeText.text = data.Range.ToString();
        if (sellPriceText != null) sellPriceText.text = data.Sell_Price.ToString();
        if (upgradeCostText != null) upgradeCostText.text = data.Upgrade_Cost.ToString();

        if (levelText != null)
            levelText.text = $"LVL {data.Level}";

        UpdateLevelBars(data.Level);

        if (towerIcons != null && towerIcons.Length > 0)
        {
            int iconIndex = data.ID switch
            {
                10000 => 0,
                10001 => 1,
                10002 => 2,
                10005 => 3,
                10006 => 3,
                10007 => 4,
                10008 => 5,
                10009 => 5,
                10010 => 6,
                _ => -1
            };

            for (int i = 0; i < towerIcons.Length; i++)
                if (towerIcons[i] != null)
                    towerIcons[i].SetActive(i == iconIndex);
        }

        UpdateDescription(data);
    }

    void UpdateLevelBars(int level)
    {
        if (lv1bar != null) lv1bar.color = level >= 1 ? lv1Color : barInactiveColor;
        if (lv2bar != null) lv2bar.color = level >= 2 ? lv2Color : barInactiveColor;
        if (lv3bar != null) lv3bar.color = level >= 3 ? lv3Color : barInactiveColor;
    }

    void UpdateDescription(TowerData data)
    {
        int towerType = data.ID switch
        {
            >= 10000 and <= 10002 => 0,
            >= 10005 and <= 10007 => 1,
            >= 10008 and <= 10010 => 2,
            _ => -1
        };

        if (towerType == -1) return;

        int levelIndex = Mathf.Clamp(data.Level - 1, 0, 2);

        SetAllDescActive(false);

        TextMeshProUGUI targetDesc = GetDescText(towerType, levelIndex);
        if (targetDesc != null)
        {
            targetDesc.gameObject.SetActive(true);
            targetDesc.text = descTexts[towerType, levelIndex];
        }
    }

    TextMeshProUGUI GetDescText(int towerType, int level)
    {
        return towerType switch
        {
            0 => level switch { 0 => purgeLv1Desc, 1 => purgeLv2Desc, 2 => purgeLv3Desc, _ => null },
            1 => level switch { 0 => qpLv1Desc, 1 => qpLv2Desc, 2 => qpLv3Desc, _ => null },
            2 => level switch { 0 => interruptLv1Desc, 1 => interruptLv2Desc, 2 => interruptLv3Desc, _ => null },
            _ => null
        };
    }

    void SetAllDescActive(bool active)
    {
        TextMeshProUGUI[] allDescs = {
            purgeLv1Desc, purgeLv2Desc, purgeLv3Desc,
            qpLv1Desc, qpLv2Desc, qpLv3Desc,
            interruptLv1Desc, interruptLv2Desc, interruptLv3Desc
        };

        foreach (var desc in allDescs)
            if (desc != null) desc.gameObject.SetActive(active);
    }
}