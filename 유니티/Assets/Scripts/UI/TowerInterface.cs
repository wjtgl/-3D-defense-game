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

    // 설명 텍스트 데이터 팩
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
            "LVL 1 퀀텀 필",
            "레벨 1과 외형은 동일",
            "포물선형 투사체로 적을 공격한다"
        },
        // Interrupt (2)
        {
            "LVL 1 인터럽트",
            "레벨 1과 외형은 동일",
            "테슬라는 강력하다!!!!!!!!!!!!"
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

        // 조작 컨트롤러 싱글톤이 존재할 경우 선택 타워 전송 보장
        if (TurretControlSystem.instance != null)
        {
            TurretControlSystem.instance.selectedTurret = turret;
        }

        RefreshUI();
        gameObject.SetActive(true);
    }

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

        // 수치 텍스트 실시간 업데이트
        if (damageText != null) damageText.text = data.Damage.ToString();
        if (attackSpeedText != null) attackSpeedText.text = data.Attack_Speed.ToString("F2");
        if (rangeText != null) rangeText.text = data.Range.ToString();
        if (sellPriceText != null) sellPriceText.text = data.Sell_Price.ToString();
        if (upgradeCostText != null) upgradeCostText.text = data.Upgrade_Cost.ToString();

        // LVL 텍스트 동기화
        if (levelText != null)
            levelText.text = $"LVL {data.Level}";

        // 레벨 바 색상 가동
        UpdateLevelBars(data.Level);

        // ★ [버그 완전 치료]: 타워.csv 마스터 시트 데이터 고유 ID에 맞춰 아이콘 인덱스를 100% 매칭했습니다.
        if (towerIcons != null && towerIcons.Length > 0)
        {
            int iconIndex = data.ID switch
            {
                10000 => 0, // Purge Lv1
                10001 => 1, // Purge Lv2
                10002 => 2, // Purge Lv3

                10005 => 3, // Quantum Pill Lv1
                10006 => 3, // Quantum Pill Lv2 (Lv1과 같은 모델 아이콘)
                10007 => 4, // Quantum Pill Lv3 (Viral Suppressor 전용 모델 아이콘)

                10008 => 5, // Interrupt Lv1
                10009 => 5, // Interrupt Lv2 (Lv1과 같은 모델 아이콘)
                10010 => 6, // Interrupt Lv3 (Arc Overload 전용 모델 아이콘)
                _ => -1
            };

            for (int i = 0; i < towerIcons.Length; i++)
            {
                if (towerIcons[i] != null)
                    towerIcons[i].SetActive(i == iconIndex);
            }
        }

        // 설명창 텍스트 교체 가동
        UpdateDescription(data);
    }

    void UpdateLevelBars(int level)
    {
        if (lv1bar != null)
            lv1bar.color = level >= 1 ? lv1Color : barInactiveColor;

        if (lv2bar != null)
            lv2bar.color = level >= 2 ? lv2Color : barInactiveColor;

        if (lv3bar != null)
            lv3bar.color = level >= 3 ? lv3Color : barInactiveColor;
    }

    /// <summary>
    /// ★ [수정 완료]: 수정된 타워 테이블 ID 범위 규칙으로 설명 데이터 인터페이스 색인 처리
    /// </summary>
    void UpdateDescription(TowerData data)
    {
        // 타워 종류 판별 (0: Purge, 1: Quantum Pill, 2: Interrupt)
        int towerType = data.ID switch
        {
            >= 10000 and <= 10002 => 0, // Purge 라인
            >= 10005 and <= 10007 => 1, // Quantum Pill 라인
            >= 10008 and <= 10010 => 2, // Interrupt 라인
            _ => -1
        };

        if (towerType == -1) return;

        // data.Level은 1,2,3으로 들어오므로 배열 인덱싱을 위해 0,1,2로 차감 처리
        int levelIndex = Mathf.Clamp(data.Level - 1, 0, 2);

        // 모든 설명 오브젝트를 안전하게 끈 뒤 해당하는 텍스트 라인만 노출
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