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

    /// <summary>
    /// ★ [수정 및 버그 완치]: 실제 타워.csv 데이터 시트의 고유 ID 구조에 맞게 프리팹 매칭 범위를 재조정했습니다.
    /// </summary>
    public GameObject GetTurretPrefab(int id)
    {
        switch (id)
        {
            // 1. Purge 라인 (10000 ~ 10002)
            case 10000: return purgeLv1;
            case 10001: return purgeLv2;
            case 10002: return purgeLv3;

            // 2. Quantum Pill 라인 (10005 ~ 10007)
            case 10005: return pillLv1;
            case 10006: return pillLv2;
            case 10007: return pillLv3;

            // 3. Interrupt 라인 (10008 ~ 10010)
            case 10008: return interruptLv1;
            case 10009: return interruptLv2;
            case 10010: return interruptLv3;
        }
        return null;
    }

    /// <summary>
    /// ★ [수정 완료]: 사운드 이펙트 전용 타워 종류 인덱스 매칭 구조 교정
    /// </summary>
    private int GetTowerTypeIndex(int id)
    {
        if (id >= 10000 && id <= 10002) return 0; // Purge 유형
        if (id >= 10005 && id <= 10007) return 1; // Quantum Pill 유형
        if (id >= 10008 && id <= 10010) return 2; // Interrupt 유형
        return 0;
    }

    // =========================================
    // 업그레이드 연산 내부 시스템 구역
    // =========================================
    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        Debug.Log("<color=lime>[함수 작동]</color> UpgradeTurret 핵심 연산 시스템 내부로 진입했습니다!");

        if (node == null || currentTurret == null)
        {
            Debug.LogError($"[연산 차단] 매개변수 누락! node 혹은 currentTurret이 null입니다. (node:{node}, turret:{currentTurret})");
            return;
        }

        string tName = currentTurret.towerName;
        int nextLevel = currentTurret.currentLevel + 1;

        if (currentTurret.currentLevel >= 3)
        {
            Debug.LogWarning($"[연산 차단] {tName}는 이미 최고 레벨(Lv.3) 상태라 연산이 거부되었습니다.");
            return;
        }

        // CSV 테이블에서 이름과 타겟 업그레이드 레벨이 정확히 일치하는 라인을 캐싱합니다.
        TowerData nextData = DataManager.instance.towerTable.Find(x => x.Tower_Name == tName && x.Level == nextLevel);

        if (nextData == null)
        {
            Debug.LogError($"[연산 차단] CSV 테이블 매칭 실패! 이름이 [{tName}]이고 레벨이 [{nextLevel}]인 데이터를 엑셀 시트에서 찾지 못해 강제 종료됩니다. 데이터 파일 구성을 확인하세요.");
            return;
        }

        if (!MoneyManager.instance.CanAfford(nextData.Upgrade_Cost))
        {
            Debug.LogWarning($"[연산 차단] 잔액 부족! 업그레이드 비용은 {nextData.Upgrade_Cost}원인데 잔액이 모자라 강제 취소됩니다.");
            return;
        }

        // 1. 비용 지불 완료 처리
        MoneyManager.instance.SpendMoney(nextData.Upgrade_Cost);
        Debug.Log($"[연산 성공] 비용 {nextData.Upgrade_Cost}원이 정상 차감되었습니다. 효과를 격발합니다!");

        // 2. 효과음 재생 연동
        SFXManager sfx = SFXManager.Instance;
        if (sfx != null)
        {
            sfx.PlayUpgradeSFX();
        }
        else
        {
            Debug.LogError("[연산 에러] SFXManager.Instance 싱글톤 주소가 메모리에 없습니다! 하이어라키 배치를 체크하세요.");
        }

        // 3. 시각 파티클 이펙트 소환
        Vector3 currentTowerPos = currentTurret.transform.position;
        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(upgradeEffect, currentTowerPos, Quaternion.identity);
            Destroy(effect, 2f);
        }

        // ── ★ [기획 규칙 제어 분기점] ──
        // Purge 타워는 업글할 때마다 1->2->3 레벨 모델이 매번 바뀌어야 하고,
        // 알약(Quantum Pill)과 전기(Interrupt) 타워는 시트상 3레벨(Viral Suppressor, Arc Overload)을 찍을 때만 최종 모델이 변환됩니다.
        bool shouldChangeModel = false;
        if (tName == "Purge") shouldChangeModel = true;
        else if (tName == "Quantum Pill" || tName == "Interrupt") shouldChangeModel = (nextLevel == 3);

        // ── 분기 A: 모델 교체 없이 스탯만 내부 업데이트하는 구역 (알약, 전기 1 -> 2레벨 등) ──
        if (!shouldChangeModel)
        {
            currentTurret.UpdateTowerStats(nextData.ID);
            Debug.Log($"<color=cyan>{tName} Lv.{nextLevel}</color> 스탯 업데이트 최종 완료!");
            return;
        }

        // ── 분기 B: 기존 포탑을 부수고 완전히 새로운 레벨의 독립된 프리팹 모델로 바꿔치기하는 구역 ──
        GameObject nextPrefab = GetTurretPrefab(nextData.ID);
        if (nextPrefab == null)
        {
            Debug.LogError($"[연산 에러] 인스펙터 리스트에 ID {nextData.ID}번에 해당하는 프리팹 슬롯이 완전히 비어있습니다! 인스펙터를 채우세요.");
            return;
        }

        GameObject oldObj = currentTurret.gameObject;

        // 새로운 타워 프리팹 인스턴스화 소환
        GameObject nextObj = Instantiate(nextPrefab, currentTowerPos, Quaternion.identity);
        node.currentTurret = nextObj;

        Turret ts = nextObj.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(nextData.ID);
            ts.parentNode = node;
        }

        // 마우스 회전 스케줄러(TowerRotator) 시스템에 새 포탑 트랜스폼 실시간으로 재등록
        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null) rotator.RegisterTower(nextObj.transform);

        // 기존 껍데기 구형 레벨 포탑 오브젝트 메모리 삭제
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

    public void SpawnSingleTurret(Node targetNode, Vector3 pos, int towerID)
    {
        if (targetNode == null) return;
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        if (data == null) return;
        if (!MoneyManager.instance.CanAfford(data.Place_Cost)) return;

        MoneyManager.instance.SpendMoney(data.Place_Cost);
        GameObject prefab = GetTurretPrefab(towerID);
        if (prefab == null) return;

        GameObject turret = Instantiate(prefab, new Vector3(pos.x, targetNode.transform.position.y, pos.z), Quaternion.identity);
        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        if (ts != null)
        {
            ts.UpdateTowerStats(towerID);
            ts.parentNode = targetNode;
        }

        TowerRotator rotator = FindFirstObjectByType<TowerRotator>();
        if (rotator != null) rotator.RegisterTower(turret.transform);

        SFXManager sfx = SFXManager.Instance;
        if (sfx != null) sfx.PlayPlaceSFX(GetTowerTypeIndex(towerID));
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