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
        if (selectedTurret == null || selectedTurret.towerID >= 10005) return;
        int nextID = selectedTurret.towerID + 1;

        // CSV 데이터 테이블에서 다음 단계 정보 찾기 
        TowerData nextData = DataManager.instance.towerTable.Find(x => x.ID == nextID);

        if (nextData != null && MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost))
            ReplaceTurret(nextID);
    }

    public void UpgradeToFullLevel()
    {
        if (selectedTurret == null || selectedTurret.towerID >= 10005) return;
        int finalID = 10005;

        TowerData finalData = DataManager.instance.towerTable.Find(x => x.ID == finalID);

        if (finalData != null && MoneyManager.instance.SpendMoney(finalData.Upgrade_Cost))
            ReplaceTurret(finalID);
    }

    private void ReplaceTurret(int newID)
    {
        // 1. 현재 타워의 부모(Node) 찾기 
        Node parentNode = selectedTurret.GetComponentInParent<Node>();
        if (parentNode == null) return;

        // 2. 새 프리팹 정보 가져오기 및 '원본 월드 크기' 기억 
        GameObject nextPrefab = BuildManager.instance.GetTurretPrefab(newID);
        Vector3 prefabWorldScale = nextPrefab.transform.lossyScale;

        // 3. 기존 타워 제거 
        Destroy(selectedTurret.gameObject);

        // 4. 새 타워 생성 및 부모 설정 (false: 로컬 좌표계 유지) 
        GameObject newObj = Instantiate(nextPrefab);
        newObj.transform.SetParent(parentNode.transform, false);

        // 5. ★ 위치 수정: SpawnPoint 없이 노드 정중앙 상단에 배치 ★
        // 발판의 두께에 따라 yOffset(0.5f) 값을 조절하세요. 
        float yOffset = 0.5f;
        newObj.transform.localPosition = new Vector3(0, yOffset, 0);
        newObj.transform.localRotation = Quaternion.identity;

        // 6. 스케일 역계산 적용 (부모의 0.01 스케일 보정) 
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
        }
    }

    public void SellSelected()
    {
        if (selectedTurret == null) return;
        Node parentNode = selectedTurret.GetComponentInParent<Node>();
        if (parentNode != null) parentNode.currentTurret = null;

        Destroy(selectedTurret.gameObject);
        selectedTurret = null;
    }
}