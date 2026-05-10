using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("레벨별 타워 프리팹")]
    public GameObject turretLv1Prefab;
    public GameObject turretLv3Prefab;
    public GameObject turretLv5Prefab;

    public int standardTowerID = 10000;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    // ID에 따라 설치할 프리팹을 반환하는 함수
    public GameObject GetTurretPrefab(int id)
    {
        if (id >= 10005) return turretLv5Prefab;
        if (id >= 10003) return turretLv3Prefab;
        return turretLv1Prefab;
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
                SpawnSingleTurret(node);
                return;
            }
        }
        Debug.Log("설치할 수 있는 빈 노드가 없습니다.");
    }

    // [실제 설치 로직] 노드 위치에 타워를 생성하고 크기를 보정함
    public void SpawnSingleTurret(Node targetNode)
    {
        // 데이터 및 비용 체크
        if (DataManager.instance == null || MoneyManager.instance == null) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == standardTowerID);
        if (data == null || !MoneyManager.instance.CanAfford(data.Place_Cost) || targetNode.currentTurret != null) return;

        MoneyManager.instance.SpendMoney(data.Place_Cost);

        // 1. 프리팹의 원래 월드 스케일을 미리 저장 (거대화 방지)
        Vector3 prefabWorldScale = turretLv1Prefab.transform.localScale;

        // 2. 타워 생성 (월드 좌표계에서 먼저 위치를 잡기 위해 부모 없이 생성)
        GameObject turret = Instantiate(turretLv1Prefab);

        // 3. ★ 위치 보정: 노드 모델의 실제 월드 중심점 계산 ★
        Renderer nodeRenderer = targetNode.GetComponentInChildren<Renderer>();
        Vector3 spawnWorldPos;

        if (nodeRenderer != null)
        {
            // 노드 모델의 정중앙(bounds.center) + 모델 높이의 절반(extents.y) 만큼 위로
            spawnWorldPos = nodeRenderer.bounds.center + new Vector3(0, nodeRenderer.bounds.extents.y, 0);
        }
        else
        {
            // Renderer가 없을 경우 노드의 Transform 위치 사용
            spawnWorldPos = targetNode.transform.position + Vector3.up * 0.5f;
        }

        // 월드 좌표로 위치를 먼저 박아버림 (부모 회전 영향 차단)
        turret.transform.position = spawnWorldPos;
        turret.transform.rotation = Quaternion.identity; // 타워는 항상 정면(하늘)을 봄

        // 4. 부모 자식 관계 설정 (worldPositionStays를 true로 하여 위에서 잡은 월드 좌표 유지)
        turret.transform.SetParent(targetNode.transform, true);

        // 5. ★ 스케일 역계산: 노드의 Scale이 0.01이어도 타워는 정상 크기로 ★
        Vector3 parentLossyScale = targetNode.transform.lossyScale;
        turret.transform.localScale = new Vector3(
            prefabWorldScale.x / parentLossyScale.x,
            prefabWorldScale.y / parentLossyScale.y,
            prefabWorldScale.z / parentLossyScale.z
        );

        // 6. 데이터 갱신 및 참조 저장
        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(standardTowerID);
            // 현재 설치한 타워를 자동으로 선택 상태로 만듦
            if (TurretControlSystem.instance != null)
                TurretControlSystem.instance.selectedTurret = ts;
        }
    }
}