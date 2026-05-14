using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("시각 효과")]
    public GameObject upgradeEffect; // 레벨업 시 터지는 파티클 프리팹

    [Header("타워 프리팹 리스트 (총 9개 슬롯)")]
    [Header("-- 1. Purge (1, 2, 3단계 외형 모두 다름) --")]
    public GameObject purgeLv1; // 10000
    public GameObject purgeLv2; // 10001
    public GameObject purgeLv3; // 10002

    [Header("-- 2. Quantum Pill (1, 2단계 외형 동일 / 3단계 다름) --")]
    public GameObject pillLv1;  // 10003
    public GameObject pillLv2;  // 10004 (에디터에서 pillLv1과 같은 프리팹 드래그)
    public GameObject pillLv3;  // 10005

    [Header("-- 3. Interrupt (1, 2단계 외형 동일 / 3단계 다름) --")]
    public GameObject interruptLv1; // 10006
    public GameObject interruptLv2; // 10007 (에디터에서 interruptLv1과 같은 프리팹 드래그)
    public GameObject interruptLv3; // 10008

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    // ID에 맞는 프리팹을 반환하는 함수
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

    // [F키] 업그레이드 로직 (이펙트 포함)
    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        string tName = currentTurret.towerName;
        int nextLevel = currentTurret.currentLevel + 1;

        // CSV에서 다음 레벨 데이터 검색
        TowerData nextData = DataManager.instance.towerTable.Find(x => x.Tower_Name == tName && x.Level == nextLevel);

        if (nextData == null) { Debug.Log($"{tName}는 이미 최고 레벨입니다."); return; }
        if (!MoneyManager.instance.CanAfford(nextData.Upgrade_Cost)) { Debug.Log("돈이 부족합니다."); return; }

        // 비용 지불
        MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost);

        // --- 레벨업 이펙트 생성 ---
        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(upgradeEffect, currentTurret.transform.position, Quaternion.identity);
            Destroy(effect, 2f); // 2초 후 이펙트 오브젝트 삭제
        }

        GameObject nextPrefab = GetTurretPrefab(nextData.ID);
        GameObject currentPrefab = GetTurretPrefab(currentTurret.towerID);

        // --- 모델 변경 여부 판단 ---
        if (nextPrefab == currentPrefab)
        {
            // 모델이 같은 경우 (Quantum Pill, Interrupt의 1->2레벨)
            currentTurret.UpdateTowerStats(nextData.ID);
            Debug.Log($"{tName} Lv.{nextLevel} 스탯 업데이트 완료 (모델 유지)");
        }
        else
        {
            // 모델이 다른 경우 (Purge의 전 레벨, 타 타워의 2->3레벨)
            Vector3 pos = currentTurret.transform.position;
            Destroy(currentTurret.gameObject);

            GameObject nextObj = Instantiate(nextPrefab, pos, Quaternion.identity);
            node.currentTurret = nextObj;

            Turret ts = nextObj.GetComponent<Turret>();
            ts.UpdateTowerStats(nextData.ID);
            ts.parentNode = node;
            Debug.Log($"{tName} Lv.{nextLevel} 모델 교체 및 업그레이드 완료");
        }
    }

    // 빈 자리에 자동 소환 (상점용)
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

    // 실제 소환 로직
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
    }

    // 판매 로직
    public void SellTurret(Node node, Turret currentTurret)
    {
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data != null) MoneyManager.instance.AddMoney(data.Sell_Price);

        Destroy(currentTurret.gameObject);
        node.currentTurret = null;
    }
}
