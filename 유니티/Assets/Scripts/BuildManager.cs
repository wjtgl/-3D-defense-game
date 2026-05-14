using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("레벨별 타워 프리팹")]
    public GameObject turretLv1Prefab;   // Purge Lv1 (ID 10000)
    public GameObject turretLv2Prefab;   // Purge Lv2 (ID 10001)
    public GameObject turretLv3Prefab;   // Purge Lv3 (ID 10002)
    public GameObject turretQPLv1Prefab; // QuantumPill Lv1 (ID 10003)
    public GameObject turretQPLv3Prefab; // QuantumPill Lv3 (ID 10005)

    public int standardTowerID = 10000;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    // ID에 따라 설치할 프리팹을 반환하는 함수
    public GameObject GetTurretPrefab(int id)
    {
        switch (id)
        {
            case 10000: return turretLv1Prefab;
            case 10001: return turretLv2Prefab;
            case 10002: return turretLv3Prefab;
            case 10005: return turretQPLv1Prefab;
            case 10007: return turretQPLv3Prefab;
            default:
                Debug.LogWarning($"[BuildManager] ID {id}에 해당하는 프리팹이 없습니다.");
                return null;
        }
    }

    // [상점 버튼용] 빈 노드를 자동으로 찾아 설치 시도
    public void SpawnSingleTurret()
    {
        GameObject[] nodes = GameObject.FindGameObjectsWithTag("Node");
        foreach (GameObject nodeObj in nodes)
        {
            Node node = nodeObj.GetComponent<Node>();
            if (node != null && node.currentTurret == null)
            {
                SpawnSingleTurret(node, node.transform.position, standardTowerID);
                return;
            }
        }
        Debug.Log("설치할 수 있는 빈 노드가 없습니다.");
    }

    /// TowerPlaceUI에서 호출 — ID 기반으로 타워 설치
    public void SpawnSingleTurret(Node targetNode, Vector3 clickWorldPos, int towerID)
    {
        if (DataManager.instance == null || MoneyManager.instance == null) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        if (data == null || !MoneyManager.instance.CanAfford(data.Place_Cost)) return;

        MoneyManager.instance.SpendMoney(data.Place_Cost);

        GameObject prefab = GetTurretPrefab(towerID);
        if (prefab == null) return;

        GameObject turret = Instantiate(prefab);

        float spawnY = targetNode.transform.position.y;
        Vector3 spawnWorldPos = new Vector3(clickWorldPos.x, spawnY, clickWorldPos.z);
        turret.transform.position = spawnWorldPos;
        turret.transform.rotation = Quaternion.identity;

        float scale = TowerPlaceUI.Instance != null ? TowerPlaceUI.Instance.towerScale : 1f;
        turret.transform.localScale = Vector3.one * scale;

        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null)
            rotator.RegisterTower(turret.transform);

        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(towerID);
            ts.parentNode = targetNode; // Node 참조 저장
            if (TurretControlSystem.instance != null)
                TurretControlSystem.instance.selectedTurret = ts;
        }
    }
}