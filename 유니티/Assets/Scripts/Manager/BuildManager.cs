using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("시각 효과")]
    public GameObject upgradeEffect;

    [Header("타워 프리팹 리스트 (총 9개 슬롯)")]
    [Header("-- 1. Purge (1, 2, 3단계 외형 모두 다름) --")]
    public GameObject purgeLv1;
    public GameObject purgeLv2;
    public GameObject purgeLv3;

    [Header("-- 2. Quantum Pill (1, 2단계 외형 동일 / 3단계 다름) --")]
    public GameObject pillLv1;
    public GameObject pillLv2;
    public GameObject pillLv3;

    [Header("-- 3. Interrupt (1, 2단계 외형 동일 / 3단계 다름) --")]
    public GameObject interruptLv1;
    public GameObject interruptLv2;
    public GameObject interruptLv3;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    public GameObject GetTurretPrefab(int id)
    {
        switch (id)
        {
            case 10000: return purgeLv1;
            case 10001: return purgeLv2;
            case 10002: return purgeLv3;
            case 10003: return pillLv1;
            case 10004: return pillLv2;
            case 10005: return pillLv3;
            case 10006: return interruptLv1;
            case 10007: return interruptLv2;
            case 10008: return interruptLv3;
            default: return null;
        }
    }

    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        string tName = currentTurret.towerName;
        int nextLevel = currentTurret.currentLevel + 1;

        TowerData nextData = DataManager.instance.towerTable.Find(x => x.Tower_Name == tName && x.Level == nextLevel);
        if (nextData == null) { Debug.Log($"{tName}는 이미 최고 레벨입니다."); return; }
        if (!MoneyManager.instance.CanAfford(nextData.Upgrade_Cost)) { Debug.Log("돈이 부족합니다."); return; }

        MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost);

        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(upgradeEffect, currentTurret.transform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        GameObject nextPrefab = GetTurretPrefab(nextData.ID);
        GameObject currentPrefab = GetTurretPrefab(currentTurret.towerID);

        if (nextPrefab == currentPrefab)
        {
            // 모델이 같은 경우: 스탯만 업데이트
            currentTurret.UpdateTowerStats(nextData.ID);
            Debug.Log($"{tName} Lv.{nextLevel} 스탯 업데이트 완료 (모델 유지)");
        }
        else
        {
            // 모델이 다른 경우: 교체
            Vector3 pos = currentTurret.transform.position;
            Destroy(currentTurret.gameObject);

            GameObject nextObj = Instantiate(nextPrefab, pos, Quaternion.identity);
            node.currentTurret = nextObj;

            Turret ts = nextObj.GetComponent<Turret>();
            ts.UpdateTowerStats(nextData.ID);
            ts.parentNode = node;

            // CenterTower 자식으로 등록 (회전 연동)
            TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
            if (rotator != null)
                rotator.RegisterTower(nextObj.transform);

            Debug.Log($"{tName} Lv.{nextLevel} 모델 교체 및 업그레이드 완료");
        }
    }

    public void SpawnSingleTurretAuto(int towerID)
    {
        GameObject[] nodes = GameObject.FindGameObjectsWithTag("Node");
        foreach (GameObject nObj in nodes)
        {
            Node node = nObj.GetComponent<Node>();
            if (node != null && node.currentTurret == null)
            {
                SpawnSingleTurret(node, node.transform.position, towerID);
                return;
            }
        }
    }

    public void SpawnSingleTurret(Node targetNode, Vector3 pos, int towerID)
    {
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        if (data == null || !MoneyManager.instance.CanAfford(data.Place_Cost)) return;

        MoneyManager.instance.SpendMoney(data.Place_Cost);
        GameObject prefab = GetTurretPrefab(towerID);

        GameObject turret = Instantiate(prefab, new Vector3(pos.x, targetNode.transform.position.y, pos.z), Quaternion.identity);
        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        ts.UpdateTowerStats(towerID);
        ts.parentNode = targetNode;

        // CenterTower 자식으로 등록 (회전 연동)
        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null)
            rotator.RegisterTower(turret.transform);
        else
            Debug.LogWarning("[BuildManager] TowerRotator를 찾을 수 없음");
    }

    public void SellTurret(Node node, Turret currentTurret)
    {
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data != null) MoneyManager.instance.AddMoney(data.Sell_Price);

        Destroy(currentTurret.gameObject);
        node.currentTurret = null;
    }
}