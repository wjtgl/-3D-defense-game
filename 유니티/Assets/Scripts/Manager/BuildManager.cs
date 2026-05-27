using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("시각 효과")]
    public GameObject upgradeEffect; // 레벨업 시 터지는 이펙트 프리팹

    [Header("타워 프리팹 리스트 (총 9개 슬롯)")]
    [Header("-- 1. Purge (1, 2, 3단계 외형 모두 다름) --")]
    public GameObject purgeLv1; // 10000
    public GameObject purgeLv2; // 10001
    public GameObject purgeLv3; // 10002

    [Header("-- 2. Quantum Pill (1,2단계 외형동일 / 3단계만 교체) --")]
    public GameObject pillLv1;  // 10003
    public GameObject pillLv2;  // 10004 인스펙터에 pillLv1과 같은 프리팹을 넣어도 안전함
    public GameObject pillLv3;  // 10005

    [Header("-- 3. Interrupt (1,2단계 외형동일 / 3단계만 교체) --")]
    public GameObject interruptLv1; // 10006
    public GameObject interruptLv2; // 10007 인스펙터에 interruptLv1과 같은 프리팹을 넣어도 안전함
    public GameObject interruptLv3; // 10008

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    // ID에 맞는 프리팹 리턴 함수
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

    // ID → 타워 종류 인덱스 변환 (SFX 배열 인덱스용)
    // 0: Purge, 1: QuantumPill, 2: Interrupt
    private int GetTowerTypeIndex(int id)
    {
        if (id >= 10000 && id <= 10002) return 0; // Purge
        if (id >= 10003 && id <= 10005) return 1; // Quantum Pill
        if (id >= 10006 && id <= 10008) return 2; // Interrupt
        return 0;
    }

    // [F키] 업그레이드 핵심 함수
    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        string tName = currentTurret.towerName;
        int nextLevel = currentTurret.currentLevel + 1;

        // 1. 최고 레벨(3레벨 초과) 업그레이드 차단
        if (currentTurret.currentLevel >= 3)
        {
            Debug.Log($"<color=red>{tName}는 이미 최고 레벨(Lv.3)이므로 더 이상 업그레이드할 수 없습니다.</color>");
            return;
        }

        // CSV 테이블에서 다음 스탯 데이터 로드
        TowerData nextData = DataManager.instance.towerTable.Find(x => x.Tower_Name == tName && x.Level == nextLevel);
        if (nextData == null)
        {
            Debug.Log($"<color=red>{tName} Lv.{nextLevel} 데이터가 테이블에 존재하지 않습니다.</color>");
            return;
        }

        // 2. 비용 결제 체크
        if (!MoneyManager.instance.CanAfford(nextData.Upgrade_Cost))
        {
            Debug.Log("<color=red>재화가 부족하여 업그레이드할 수 없습니다.</color>");
            return;
        }

        // 재화 차감
        MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost);

        // 3. 레벨업 이펙트 생성
        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(upgradeEffect, currentTurret.transform.position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        // 업그레이드 효과음 재생 (모든 검증 통과 후 한 번만 호출)
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayUpgradeSFX();

        // 4. 모델 변경 규칙 처리 판별 조건문
        bool shouldChangeModel = false;

        if (tName == "Purge")
        {
            shouldChangeModel = true;
        }
        else if (tName == "Quantum Pill" || tName == "Interrupt")
        {
            shouldChangeModel = (nextLevel == 3);
        }

        // 5. 판별 결과에 따른 타워 생성/스탯 변경 분기
        if (!shouldChangeModel)
        {
            // [모델 유지 케이스] 기존 오브젝트를 유지하고 스탯 데이터만 새로 덮어씌움
            currentTurret.UpdateTowerStats(nextData.ID);
            Debug.Log($"<color=cyan>{tName} Lv.{nextLevel} 스탯 업데이트 완료! (모델 유지 규칙 적용)</color>");
        }
        else
        {
            // [모델 교체 케이스] 기존 오브젝트 제거 후 새로운 레벨 프리팹 소환
            GameObject nextPrefab = GetTurretPrefab(nextData.ID);
            if (nextPrefab == null)
            {
                Debug.LogError($"[BuildManager] {nextData.ID}번에 해당하는 프리팹이 리스트에 등록되지 않았습니다.");
                return;
            }

            Vector3 pos = currentTurret.transform.position;
            Destroy(currentTurret.gameObject);

            // 새 타워 생성
            GameObject nextObj = Instantiate(nextPrefab, pos, Quaternion.identity);
            node.currentTurret = nextObj;

            Turret ts = nextObj.GetComponent<Turret>();
            ts.UpdateTowerStats(nextData.ID);
            ts.parentNode = node;

            // 회전축 연동 스크립트가 있다면 재등록
            TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
            if (rotator != null)
                rotator.RegisterTower(nextObj.transform);

            Debug.Log($"<color=green>{tName} Lv.{nextLevel} 모델 교체 및 업그레이드 완료!</color>");
        }
    }

    // 기본 최초 소환 자동 탐색 함수 (상점용)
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

    // 빈 노드 배치 함수
    public void SpawnSingleTurret(Node targetNode, Vector3 pos, int towerID)
    {
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        if (data == null || !MoneyManager.instance.CanAfford(data.Place_Cost)) return;

        MoneyManager.instance.SpendMoney(data.Place_Cost);
        GameObject prefab = GetTurretPrefab(towerID);

        if (prefab == null) return;

        GameObject turret = Instantiate(prefab, new Vector3(pos.x, targetNode.transform.position.y, pos.z), Quaternion.identity);
        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        ts.UpdateTowerStats(towerID);
        ts.parentNode = targetNode;

        // 회전 연동 등록
        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null)
            rotator.RegisterTower(turret.transform);

        // 설치 효과음 재생
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayPlaceSFX(GetTowerTypeIndex(towerID));
    }

    // 타워 파괴 및 판매
    public void SellTurret(Node node, Turret currentTurret)
    {
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == currentTurret.towerID);
        if (data != null) MoneyManager.instance.AddMoney(data.Sell_Price);

        Destroy(currentTurret.gameObject);
        node.currentTurret = null;
    }
}