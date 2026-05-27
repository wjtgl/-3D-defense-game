using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
    // Tower_LVL 텍스트 오브젝트 연결
    public TextMeshProUGUI levelText;

    [Header("레벨 바 (lv1bar, lv2bar, lv3bar)")]
    public Image lv1bar; // 1렙 활성 시 빨강
    public Image lv2bar; // 2렙 활성 시 노랑
    public Image lv3bar; // 3렙 활성 시 초록

    [Header("레벨 바 색상")]
    public Color barInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f); // 비활성 회색
    public Color lv1Color = new Color(1f, 0.2f, 0.2f, 1f);           // 빨강
    public Color lv2Color = new Color(1f, 0.85f, 0f, 1f);            // 노랑
    public Color lv3Color = new Color(0.2f, 1f, 0.2f, 1f);           // 초록

    [Header("타워 아이콘 (TowerIcons)")]
    public GameObject[] towerIcons; // Tower_Icon_lvl1~7 순서대로 연결

    [Header("설명창 텍스트")]
    // PURGE 설명 (LVL1, LVL2, LVL3)
    public TextMeshProUGUI purgeLv1Desc;
    public TextMeshProUGUI purgeLv2Desc;
    public TextMeshProUGUI purgeLv3Desc;

    // QUANTUMPILL 설명 (LVL1, LVL2, LVL3)
    public TextMeshProUGUI qpLv1Desc;
    public TextMeshProUGUI qpLv2Desc;
    public TextMeshProUGUI qpLv3Desc;

    // INTERRUPT 설명 (LVL1, LVL2, LVL3)
    public TextMeshProUGUI interruptLv1Desc;
    public TextMeshProUGUI interruptLv2Desc;
    public TextMeshProUGUI interruptLv3Desc;

    // 설명 텍스트 (추후 수정 가능)
    private static readonly string[,] descTexts = new string[3, 3]
    {
        // Purge (0)
        {
            "LVL 1 퍼지",
            "얘 왜 레벨 3보다 공속이 빠르죠?",
            "아이러니하게도 레벨 2보다 공속이 느림"
        },
        // Quantum Pill (1)
        {
            "LVL 1 퀀텀 필", // 슬로우 공격 기능 필요함
            "레벨 1과 외형은 동일",
            "포물선형 투사체로 적을 공격한다"
        },
        // Interrupt (2)
        {
            "LVL 1 인터럽트",
            "레벨 1과 외형은 동일",
            "테슬라는 강력하다!!!!!!!!!!!!" // << wtf is this
        }
    };

    private Turret currentTurret;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    // 타워 클릭 시 호출
    public void OpenUI(Turret turret)
    {
        currentTurret = turret;
        TurretControlSystem.instance.selectedTurret = turret;
        RefreshUI();
        gameObject.SetActive(true);
    }

    // X 버튼 On Click()에 연결
    public void CloseUI()
    {
        currentTurret = null;
        gameObject.SetActive(false);
    }

    void RefreshUI()
    {
        if (currentTurret == null || DataManager.instance == null) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data == null)
        {
            Debug.LogWarning($"[TowerInterface] ID {currentTurret.towerID} 에 해당하는 타워 데이터 없음");
            return;
        }

        // 수치 텍스트 업데이트
        if (damageText != null) damageText.text = data.Damage.ToString();
        if (attackSpeedText != null) attackSpeedText.text = data.Attack_Speed.ToString();
        if (rangeText != null) rangeText.text = data.Range.ToString();
        if (sellPriceText != null) sellPriceText.text = data.Sell_Price.ToString();
        if (upgradeCostText != null) upgradeCostText.text = data.Upgrade_Cost.ToString();

        // LVL 텍스트 업데이트
        if (levelText != null)
            levelText.text = $"LVL {data.Level}";

        // 레벨 바 색상 업데이트
        UpdateLevelBars(data.Level);

        // 타워 아이콘 활성화
        if (towerIcons != null)
        {
            int iconIndex = data.ID switch
            {
                10000 => 0, // Purge Lv1
                10001 => 1, // Purge Lv2
                10002 => 2, // Purge Lv3
                10003 => 3, // QP Lv1
                10004 => 3, // QP Lv2 (Lv1과 같은 아이콘)
                10005 => 4, // QP Lv3
                10006 => 5, // Interrupt Lv1
                10007 => 5, // Interrupt Lv2 (Lv1과 같은 아이콘)
                10008 => 6, // Interrupt Lv3
                _ => -1
            };
            for (int i = 0; i < towerIcons.Length; i++)
            {
                if (towerIcons[i] != null)
                    towerIcons[i].SetActive(i == iconIndex);
            }
        }

        // 설명창 업데이트
        UpdateDescription(data);
    }

    // 레벨 바 색상 갱신
    void UpdateLevelBars(int level)
    {
        // 1렙: lv1bar만 빨강, 나머지 회색
        // 2렙: lv1bar 빨강, lv2bar 노랑, lv3bar 회색
        // 3렙: lv1bar 빨강, lv2bar 노랑, lv3bar 초록
        if (lv1bar != null)
            lv1bar.color = level >= 1 ? lv1Color : barInactiveColor;

        if (lv2bar != null)
            lv2bar.color = level >= 2 ? lv2Color : barInactiveColor;

        if (lv3bar != null)
            lv3bar.color = level >= 3 ? lv3Color : barInactiveColor;
    }

    // 설명창 텍스트 갱신
    void UpdateDescription(TowerData data)
    {
        // 타워 종류 판별 (0: Purge, 1: QP, 2: Interrupt)
        int towerType = data.ID switch
        {
            >= 10000 and <= 10002 => 0,
            >= 10003 and <= 10005 => 1,
            >= 10006 and <= 10008 => 2,
            _ => -1
        };

        if (towerType == -1) return;

        int level = data.Level - 1; // 0~2 인덱스

        // 모든 설명 텍스트 비활성화 후 해당하는 것만 활성화
        SetAllDescActive(false);

        TextMeshProUGUI targetDesc = GetDescText(towerType, level);
        if (targetDesc != null)
        {
            targetDesc.gameObject.SetActive(true);
            targetDesc.text = descTexts[towerType, level];
        }
    }

    // 타워 종류/레벨에 맞는 설명 텍스트 반환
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

    // 모든 설명 텍스트 활성/비활성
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