using UnityEngine;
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

    [Header("레벨 패널 (Level_Panel)")]
    public GameObject[] levelIcons; // Tower_LVL1, LVL2, LVL3 순서대로 연결

    [Header("타워 아이콘 (TowerIcons)")]
    public GameObject[] towerIcons; // Tower_Icon_lvl1, lvl2, lvl3 순서대로 연결

    private Turret currentTurret;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false); // 시작 시 비활성화
    }

    // 타워 클릭 시 호출 (Turret.OnMouseDown에서 호출)
    public void OpenUI(Turret turret)
    {
        currentTurret = turret;
        TurretControlSystem.instance.selectedTurret = turret; // 추가
        RefreshUI();
        gameObject.SetActive(true);
    }

    // TI_X_Button On Click()에 연결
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

        // 레벨 아이콘 활성화 (Level 1=인덱스0, 2=인덱스1, 3=인덱스2)
        if (levelIcons != null)
        {
            for (int i = 0; i < levelIcons.Length; i++)
            {
                if (levelIcons[i] != null)
                    levelIcons[i].SetActive(i == data.Level - 1);
            }
        }

        // 타워 아이콘 활성화 (towerID 기준으로 직접 매핑)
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
    }
}