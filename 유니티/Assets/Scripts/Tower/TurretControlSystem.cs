using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

public class TurretControlSystem : MonoBehaviour
{
    public static TurretControlSystem instance;
    public static TurretControlSystem Instance => instance;

    public Turret selectedTurret;

    void Awake() => instance = this;

    void Update()
    {
        if (selectedTurret == null) return;

        // X 키: 판매
        if (Input.GetKeyDown(KeyCode.X)) SellSelected();

        // F 키: 업그레이드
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

        TowerData nextData = DataManager.instance.towerTable.Find(x =>
            x.Tower_Name == currentData.Tower_Name && x.Level == currentData.Level + 1);
        if (nextData == null) { Debug.LogWarning($"[Upgrade] 최대 레벨. Tower_Name: {currentData.Tower_Name}, Level: {currentData.Level}"); return; }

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

        TowerData finalData = DataManager.instance.towerTable
            .FindAll(x => x.Tower_Name == currentData.Tower_Name)
            .OrderByDescending(x => x.Level)
            .FirstOrDefault();

        if (finalData == null || finalData.ID == selectedTurret.towerID) return;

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
        Node parentNode = selectedTurret.parentNode;
        if (parentNode == null) { Debug.LogWarning("[Upgrade] parentNode 없음"); return; }

        GameObject nextPrefab = BuildManager.instance.GetTurretPrefab(newID);
        if (nextPrefab == null) { Debug.LogWarning($"[Upgrade] 프리팹 없음, ID: {newID}"); return; }

        Vector3 pos = selectedTurret.transform.position;

        // 업그레이드 사운드 격발 완벽 연동
        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayUpgradeSFX();
        }

        // 업그레이드 이펙트 생성
        if (BuildManager.instance.upgradeEffect != null)
        {
            GameObject effect = Instantiate(BuildManager.instance.upgradeEffect, pos, Quaternion.identity);
            Destroy(effect, 2f);
        }

        Destroy(selectedTurret.gameObject);

        GameObject newObj = Instantiate(nextPrefab, pos, Quaternion.identity);
        parentNode.currentTurret = newObj;

        Turret newTs = newObj.GetComponent<Turret>();
        if (newTs != null)
        {
            newTs.UpdateTowerStats(newID);
            newTs.parentNode = parentNode;
            selectedTurret = newTs;
        }

        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null)
            rotator.RegisterTower(newObj.transform);

        TowerInterface.Instance?.OpenUI(newTs);
    }

    public void SellSelected()
    {
        if (selectedTurret == null) return;

        Node parentNode = selectedTurret.parentNode;
        if (parentNode != null) parentNode.currentTurret = null;

        Destroy(selectedTurret.gameObject);
        selectedTurret = null;
        TowerInterface.Instance?.CloseUI();
    }
}