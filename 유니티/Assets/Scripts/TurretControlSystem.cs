using System.Linq;
using UnityEngine;

public class TurretControlSystem : MonoBehaviour
{
    public static TurretControlSystem instance;
    public Turret selectedTurret;

    void Awake() => instance = this;

    void Update()
    {
        if (selectedTurret == null) return;

        // X 키: 판매
        if (Input.GetKeyDown(KeyCode.X)) SellSelected();

        // F 키: 업그레이드 조작
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.F))
            UpgradeToFullLevel();
        else if (Input.GetKeyDown(KeyCode.F))
            UpgradeStepByStep();
    }

    public void UpgradeStepByStep()
    {
        if (selectedTurret == null) return;

        TowerData currentData = DataManager.instance.towerTable.Find(x => x.ID == selectedTurret.towerID);
        if (currentData == null) { Debug.LogWarning($"[Upgrade] currentData 없음, ID: {selectedTurret.towerID}"); return; }

        // 같은 Tower_Name 중 다음 레벨 찾기
        TowerData nextData = DataManager.instance.towerTable.Find(x =>
            x.Tower_Name == currentData.Tower_Name && x.Level == currentData.Level + 1);
        if (nextData == null) { Debug.LogWarning($"[Upgrade] 최대 레벨 또는 nextData 없음. Tower_Name: {currentData.Tower_Name}, Level: {currentData.Level}"); return; }

        Debug.Log($"[Upgrade] 업그레이드 시도: {currentData.Tower_Name} Lv{currentData.Level} → Lv{nextData.Level}, 비용: {currentData.Upgrade_Cost}");

        // 업그레이드 비용은 현재 타워의 Upgrade_Cost
        if (MoneyManager.instance.SpendMoney(currentData.Upgrade_Cost))
            ReplaceTurret(nextData.ID);
        else
            Debug.LogWarning($"[Upgrade] 돈 부족. 필요: {currentData.Upgrade_Cost}");
    }

    public void UpgradeToFullLevel()
    {
        if (selectedTurret == null) return;

        TowerData currentData = DataManager.instance.towerTable.Find(x => x.ID == selectedTurret.towerID);
        if (currentData == null) return;

        // 같은 Tower_Name 중 최대 레벨 찾기
        TowerData finalData = DataManager.instance.towerTable
            .FindAll(x => x.Tower_Name == currentData.Tower_Name)
            .OrderByDescending(x => x.Level)
            .FirstOrDefault();

        if (finalData == null || finalData.ID == selectedTurret.towerID) return; // 이미 최대

        // 최대 레벨까지의 총 비용 합산
        int totalCost = DataManager.instance.towerTable
            .FindAll(x => x.Tower_Name == currentData.Tower_Name && x.Level >= currentData.Level && x.Level < finalData.Level)
            .Sum(x => x.Upgrade_Cost);

        if (MoneyManager.instance.SpendMoney(totalCost))
            ReplaceTurret(finalData.ID);
        else
            Debug.LogWarning($"[Upgrade] 돈 부족. 필요: {totalCost}");
    }

    private void ReplaceTurret(int newID)
    {
        // 1. 현재 타워의 부모(Node) 찾기
        Node parentNode = selectedTurret.GetComponentInParent<Node>();
        if (parentNode == null) { Debug.LogWarning("[Upgrade] parentNode 없음"); return; }

        Debug.Log($"[Upgrade] parentNode: {parentNode.name}");

        // 2. 새 프리팹 가져오기
        GameObject nextPrefab = BuildManager.instance.GetTurretPrefab(newID);
        if (nextPrefab == null) { Debug.LogWarning($"[Upgrade] 프리팹 없음, ID: {newID}"); return; }

        Vector3 prefabWorldScale = nextPrefab.transform.lossyScale;

        // 3. 기존 타워 제거
        Destroy(selectedTurret.gameObject);

        // 4. 새 타워 생성 및 부모 설정
        GameObject newObj = Instantiate(nextPrefab);
        newObj.transform.SetParent(parentNode.transform, false);

        // 5. 위치/회전 설정
        float yOffset = 0.5f;
        newObj.transform.localPosition = new Vector3(0, yOffset, 0);
        newObj.transform.localRotation = Quaternion.identity;

        // 6. 스케일 역계산
        Vector3 parentScale = parentNode.transform.lossyScale;
        newObj.transform.localScale = new Vector3(
            prefabWorldScale.x / parentScale.x,
            prefabWorldScale.y / parentScale.y,
            prefabWorldScale.z / parentScale.z
        );

        // 7. 데이터 및 참조 갱신
        parentNode.currentTurret = newObj;
        Turret newTs = newObj.GetComponent<Turret>();
        if (newTs != null)
        {
            newTs.UpdateTowerStats(newID);
            selectedTurret = newTs;
            TowerInterface.Instance?.OpenUI(newTs); // UI 갱신
        }
    }

    public void SellSelected()
    {
        if (selectedTurret == null) return;

        Node parentNode = selectedTurret.GetComponentInParent<Node>();
        if (parentNode != null) parentNode.currentTurret = null;

        Destroy(selectedTurret.gameObject);
        selectedTurret = null;
        TowerInterface.Instance?.CloseUI(); // 판매 시 UI 닫기
    }
}