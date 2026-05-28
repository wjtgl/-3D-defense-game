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

        // 같은 Tower_Name 중 다음 레벨 찾기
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

        // 같은 Tower_Name 중 최대 레벨 찾기
        TowerData finalData = DataManager.instance.towerTable
            .FindAll(x => x.Tower_Name == currentData.Tower_Name)
            .OrderByDescending(x => x.Level)
            .FirstOrDefault();

        if (finalData == null || finalData.ID == selectedTurret.towerID) return;

        // 최대 레벨까지 총 비용 합산
        int totalCost = DataManager.instance.towerTable
            .FindAll(x => x.Tower_Name == currentData.Tower_Name && x.Level >= currentData.Level && x.Level < finalData.Level)
            .Sum(x => x.Upgrade_Cost);

        if (MoneyManager.instance.SpendMoney(totalCost))
            ReplaceTurret(finalData.ID);
        else
            Debug.LogWarning($"[Upgrade] 돈 부족. 필요: {totalCost}");
    }

    // ==========================================================
    // 실제 타워 교체 및 시각/청각 연출 가동 구역
    // ==========================================================
    private void ReplaceTurret(int newID)
    {
        Node parentNode = selectedTurret.parentNode;
        if (parentNode == null) { Debug.LogWarning("[Upgrade] parentNode 없음"); return; }

        GameObject nextPrefab = BuildManager.instance.GetTurretPrefab(newID);
        if (nextPrefab == null) { Debug.LogWarning($"[Upgrade] 프리팹 없음, ID: {newID}"); return; }

        Vector3 pos = selectedTurret.transform.position;

        // ★★★ [누락되었던 핵심 사운드 코드 추가] ★★★
        // 이펙트가 터지고 모델이 교체되기 직전, 돈이 정상 차감된 이 타이밍에 사운드를 강제 격발합니다.
        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayUpgradeSFX();
        }
        else
        {
            Debug.LogWarning("[TurretControlSystem] SFXManager 싱글톤을 찾을 수 없어 사운드를 생략합니다.");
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