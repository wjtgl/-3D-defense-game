using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("시각 효과")]
    public GameObject upgradeEffect;

    [Header("타워 프리팹 리스트 (타워.csv ID와 1:1 정밀 매칭)")]
    [Tooltip("ID: 10000 (Purge Lv.1)")] public GameObject purgeLv1;
    [Tooltip("ID: 10001 (Purge Lv.2)")] public GameObject purgeLv2;
    [Tooltip("ID: 10002 (Purge Lv.3)")] public GameObject purgeLv3;

    [Tooltip("ID: 10005 (Quantum Pill Lv.1)")] public GameObject pillLv1;
    [Tooltip("ID: 10006 (Quantum Pill Lv.2)")] public GameObject pillLv2;
    [Tooltip("ID: 10007 (Quantum Pill Lv.3)")] public GameObject pillLv3;

    [Tooltip("ID: 10008 (Interrupt Lv.1)")] public GameObject interruptLv1;
    [Tooltip("ID: 10009 (Interrupt Lv.2)")] public GameObject interruptLv2;
    [Tooltip("ID: 10010 (Interrupt Lv.3)")] public GameObject interruptLv3;

    [Header("단축키 설정")]
    public KeyCode upgradeKey = KeyCode.F;
    public Camera mainCamera;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void Update()
    {
        if (Input.GetKeyDown(upgradeKey))
        {
            Debug.Log($"<color=yellow>[단축키 감지]</color> 키보드 {upgradeKey} 키 입력을 확인했습니다.");

            if (mainCamera == null)
            {
                Debug.LogError("[단축키 에러] 메인 카메라가 연결되지 않아 마우스 좌표를 계산할 수 없습니다.");
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                Debug.Log($"[단축키 성공] 마우스가 무언가와 충돌함: {hit.collider.gameObject.name}");
                Node node = hit.collider.GetComponent<Node>();

                if (node == null)
                {
                    Debug.LogWarning($"[단축키 차단] 충돌한 오브젝트({hit.collider.gameObject.name})에 'Node' 스크립트 컴포넌트가 없습니다!");
                    return;
                }

                if (node.currentTurret == null)
                {
                    Debug.LogWarning("[단축키 차단] 노드는 찾았으나, 그 위에 배치된 타워(currentTurret)가 비어있습니다.");
                    return;
                }

                Turret currentTurret = node.currentTurret.GetComponent<Turret>();
                if (currentTurret == null)
                {
                    Debug.LogError("[단축키 에러] 노드 위에 오브젝트는 있으나 'Turret' 컴포넌트를 찾을 수 없습니다.");
                    return;
                }

                Debug.Log($"[단축키 최종통과] {currentTurret.towerName} 타워를 조준하여 UpgradeTurret 함수를 호출합니다!");
                UpgradeTurret(node, currentTurret);
            }
            else
            {
                Debug.LogWarning("[단축키 실패] 마우스 위치에 마땅한 콜라이더(오브젝트)가 감지되지 않았습니다.");
            }
        }
    }

    public GameObject GetTurretPrefab(int id)
    {
        switch (id)
        {
            case 10000: return purgeLv1;
            case 10001: return purgeLv2;
            case 10002: return purgeLv3;
            case 10005: return pillLv1;
            case 10006: return pillLv2;
            case 10007: return pillLv3;
            case 10008: return interruptLv1;
            case 10009: return interruptLv2;
            case 10010: return interruptLv3;
        }
        return null;
    }

    private int GetTowerTypeIndex(int id)
    {
        if (id >= 10000 && id <= 10002) return 0;
        if (id >= 10005 && id <= 10007) return 1;
        if (id >= 10008 && id <= 10010) return 2;
        return 0;
    }

    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        Debug.Log("<color=lime>[함수 작동]</color> UpgradeTurret 핵심 연산 시스템 내부로 진입했습니다!");

        if (node == null || currentTurret == null)
        {
            Debug.LogError($"[연산 차단] 매개변수 누락! node 혹은 currentTurret이 null입니다.");
            return;
        }

        string tName = currentTurret.towerName;
        int nextLevel = currentTurret.currentLevel + 1;

        if (currentTurret.currentLevel >= 3)
        {
            Debug.LogWarning($"[연산 차단] {tName}는 이미 최고 레벨(Lv.3) 상태라 연산이 거부되었습니다.");
            return;
        }

        TowerData nextData = DataManager.instance.towerTable.Find(x => x.Tower_Name == tName && x.Level == nextLevel);

        if (nextData == null)
        {
            Debug.LogError($"[연산 차단] CSV 테이블 매칭 실패! 이름: [{tName}] 레벨: [{nextLevel}]");
            return;
        }

        if (!MoneyManager.instance.CanAfford(nextData.Upgrade_Cost))
        {
            Debug.LogWarning($"[연산 차단] 잔액 부족! 업그레이드 비용: {nextData.Upgrade_Cost}");
            return;
        }

        MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost);

        SFXManager sfx = SFXManager.Instance;
        if (sfx != null) sfx.PlayUpgradeSFX();

        Vector3 currentTowerPos = currentTurret.transform.position;
        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(upgradeEffect, currentTowerPos, Quaternion.identity);
            effect.transform.localScale = Vector3.one * 0.3f;
            Destroy(effect, 2f);
        }

        bool shouldChangeModel = false;
        if (tName == "Purge") shouldChangeModel = true;
        else if (tName == "Quantum Pill" || tName == "Interrupt") shouldChangeModel = (nextLevel == 3);

        // ── 분기 A: 스탯만 업데이트 ──
        if (!shouldChangeModel)
        {
            currentTurret.UpdateTowerStats(nextData.ID);

            currentTurret.Select();
            if (TowerInterface.Instance != null)
                TowerInterface.Instance.OpenUI(currentTurret);

            Debug.Log($"<color=cyan>{tName} Lv.{nextLevel}</color> 스탯 업데이트 최종 완료!");
            return;
        }

        // ── 분기 B: 모델 교체 ──
        GameObject nextPrefab = GetTurretPrefab(nextData.ID);
        if (nextPrefab == null)
        {
            Debug.LogError($"[연산 에러] ID {nextData.ID}번 프리팹 슬롯이 비어있습니다!");
            return;
        }

        GameObject oldObj = currentTurret.gameObject;
        GameObject nextObj = Instantiate(nextPrefab, currentTowerPos, Quaternion.identity);
        node.currentTurret = nextObj;

        Turret ts = nextObj.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(nextData.ID);
            ts.parentNode = node;
        }

        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null) rotator.RegisterTower(nextObj.transform);

        if (ts != null) ts.Select();
        if (TowerInterface.Instance != null && ts != null)
            TowerInterface.Instance.OpenUI(ts);

        Destroy(oldObj);

        Debug.Log($"<color=green>{tName} Lv.{nextLevel}</color> 모델 교체형 프리팹 업그레이드 최종 완료!");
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

    public GameObject SpawnSingleTurret(Node targetNode, Vector3 pos, int towerID)
    {
        if (targetNode == null) return null;
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        if (data == null) return null;
        if (!MoneyManager.instance.CanAfford(data.Place_Cost)) return null;

        MoneyManager.instance.SpendMoney(data.Place_Cost);
        GameObject prefab = GetTurretPrefab(towerID);
        if (prefab == null) return null;

        Vector3 spawnCenterPos = targetNode.GetSpawnPosition();
        Vector3 finalSpawnPos = new Vector3(spawnCenterPos.x, targetNode.transform.position.y, spawnCenterPos.z);

        GameObject turret = Instantiate(prefab, finalSpawnPos, Quaternion.identity);
        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(towerID);
            ts.parentNode = targetNode;
            ts.Deselect();
        }

        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null) rotator.RegisterTower(turret.transform);

        SFXManager sfx = SFXManager.Instance;
        if (sfx != null) sfx.PlayPlaceSFX(GetTowerTypeIndex(towerID));

        return turret;
    }

    public void SellTurret(Node node, Turret currentTurret)
    {
        if (node == null || currentTurret == null) return;
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data != null) MoneyManager.instance.AddMoney(data.Sell_Price);

        Destroy(currentTurret.gameObject);
        node.currentTurret = null;
    }
}