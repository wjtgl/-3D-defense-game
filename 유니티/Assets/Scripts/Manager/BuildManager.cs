using System.Collections.Generic;
using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("시각 효과")]
    public GameObject upgradeEffect;

    [Header("타워 프리팹 리스트")]
    public GameObject purgeLv1;
    public GameObject purgeLv2;
    public GameObject purgeLv3;

    public GameObject pillLv1;
    public GameObject pillLv2;
    public GameObject pillLv3;

    public GameObject interruptLv1;
    public GameObject interruptLv2;
    public GameObject interruptLv3;

    [Header("단축키 설정")]
    public KeyCode upgradeKey = KeyCode.F;
    public Camera mainCamera;

    // 같은 노드에서 같은 프레임에 업그레이드·판매 중복 실행 방지
    private readonly Dictionary<Node, int> lastActionFrames =
        new Dictionary<Node, int>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // 키 입력은 TurretControlSystem에서만 처리합니다.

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

            default: return null;
        }
    }

    private int GetTowerTypeIndex(int id)
    {
        if (id >= 10000 && id <= 10002) return 0;
        if (id >= 10005 && id <= 10007) return 1;
        if (id >= 10008 && id <= 10010) return 2;

        return 0;
    }

    private bool IsGameOver()
    {
        return GameManager.instance != null &&
               GameManager.instance.isGameOver;
    }

    private bool IsCurrentTower(Node node, Turret turret)
    {
        return node != null &&
               turret != null &&
               node.currentTurret == turret.gameObject;
    }

    private bool WasProcessedThisFrame(Node node)
    {
        return lastActionFrames.TryGetValue(
                   node,
                   out int frame
               ) &&
               frame == Time.frameCount;
    }

    public void UpgradeTurret(Node node, Turret currentTurret)
    {
        TryUpgradeTurret(node, currentTurret, false);
    }

    public bool TryUpgradeTurret(
        Node node,
        Turret currentTurret,
        bool toFullLevel)
    {
        if (IsGameOver() ||
            !IsCurrentTower(node, currentTurret))
        {
            return false;
        }

        if (!Stage1TutorialController.CanUpgrade(currentTurret)) return false;
        if (Stage1TutorialController.UseSingleUpgradeForTutorial(currentTurret))
            toFullLevel = false;

        if (WasProcessedThisFrame(node))
            return false;

        if (!currentTurret.CanUpgrade)
        {
            Debug.LogWarning(
                "[Upgrade] 락다운 또는 스턴 상태라 업그레이드할 수 없습니다."
            );
            return false;
        }

        if (DataManager.instance == null ||
            MoneyManager.instance == null)
        {
            return false;
        }

        TowerData currentData =
            DataManager.instance.towerTable.Find(
                x => x.ID == currentTurret.towerID
            );

        if (currentData == null)
        {
            Debug.LogError(
                $"[Upgrade] 현재 타워 데이터 없음: " +
                $"{currentTurret.towerID}"
            );
            return false;
        }

        if (currentData.Level < 1 || currentData.Level >= 3)
            return false;

        int targetLevel = toFullLevel
            ? 3
            : currentData.Level + 1;

        TowerData targetData = currentData;
        long totalCost = 0;

        // 현재 레벨에서 다음 레벨로 넘어가는 비용을 합산
        for (int level = currentData.Level;
             level < targetLevel;
             level++)
        {
            TowerData fromData =
                DataManager.instance.towerTable.Find(
                    x => x.Tower_Name == currentData.Tower_Name &&
                         x.Level == level
                );

            TowerData nextData =
                DataManager.instance.towerTable.Find(
                    x => x.Tower_Name == currentData.Tower_Name &&
                         x.Level == level + 1
                );

            if (fromData == null || nextData == null)
            {
                Debug.LogError(
                    $"[Upgrade] 레벨 데이터 누락: " +
                    $"{currentData.Tower_Name} " +
                    $"{level} → {level + 1}"
                );
                return false;
            }

            if (fromData.Upgrade_Cost <= 0)
            {
                Debug.LogError(
                    $"[Upgrade] 업그레이드 비용 오류: " +
                    $"ID={fromData.ID}, " +
                    $"비용={fromData.Upgrade_Cost}"
                );
                return false;
            }

            totalCost += fromData.Upgrade_Cost;
            targetData = nextData;
        }

        if (totalCost > int.MaxValue)
            return false;

        int cost = (int)totalCost;

        // 기존 모델 교체 규칙 유지
        bool changeModel =
            currentData.Tower_Name == "Purge" ||
            (
                (currentData.Tower_Name == "Quantum Pill" ||
                 currentData.Tower_Name == "Interrupt") &&
                targetData.Level == 3
            );

        GameObject nextPrefab = null;

        // 결제 전에 프리팹과 필수 컴포넌트 검증
        if (changeModel)
        {
            nextPrefab = GetTurretPrefab(targetData.ID);

            if (nextPrefab == null ||
                nextPrefab.GetComponent<Turret>() == null)
            {
                Debug.LogError(
                    $"[Upgrade] 프리팹 또는 Turret 없음: " +
                    $"ID={targetData.ID}"
                );
                return false;
            }
        }

        if (Stage1TutorialController.ShouldWaitForTutorial(gameObject.scene))
            Stage1TutorialController.PreparePracticeMoney(cost);
        int beforeGold = MoneyManager.instance.currentGold;

        // 결제 성공한 경우에만 타워 변경
        if (!MoneyManager.instance.SpendMoney(cost))
        {
            Debug.LogWarning(
                $"[Upgrade] 잔액 부족: " +
                $"보유={beforeGold}, 필요={cost}"
            );
            return false;
        }

        lastActionFrames[node] = Time.frameCount;

        Vector3 position = currentTurret.transform.position;
        Turret upgradedTurret = currentTurret;

        if (changeModel)
        {
            GameObject oldObject = currentTurret.gameObject;

            GameObject nextObject = Instantiate(
                nextPrefab,
                position,
                Quaternion.identity
            );

            upgradedTurret = nextObject.GetComponent<Turret>();
            upgradedTurret.UpdateTowerStats(targetData.ID);
            upgradedTurret.parentNode = node;

            node.currentTurret = nextObject;

            currentTurret.Deselect();

            // Destroyはフレーム末なので先に旧タワーを無効化
            oldObject.SetActive(false);
            Destroy(oldObject);

            TowerRotator rotator =
                FindFirstObjectByType<TowerRotator>();

            if (rotator != null)
                rotator.RegisterTower(nextObject.transform);
        }
        else
        {
            currentTurret.UpdateTowerStats(targetData.ID);
        }

        if (TurretControlSystem.instance != null)
        {
            TurretControlSystem.instance.selectedTurret =
                upgradedTurret;
        }

        upgradedTurret.Select();

        if (TowerInterface.Instance != null)
            TowerInterface.Instance.OpenUI(upgradedTurret);

        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayUpgradeSFX();

        if (upgradeEffect != null)
        {
            GameObject effect = Instantiate(
                upgradeEffect,
                position,
                Quaternion.identity
            );

            effect.transform.localScale =
                Vector3.one * 0.3f;

            Destroy(effect, 2f);
        }

        Debug.Log(
            $"[Upgrade] 성공: {currentData.Tower_Name} " +
            $"Lv.{currentData.Level} → Lv.{targetData.Level}, " +
            $"결제={cost}, " +
            $"잔액={beforeGold} → " +
            $"{MoneyManager.instance.currentGold}"
        );

        Stage1TutorialController.NotifyTowerUpgraded(node, upgradedTurret);
        return true;
    }

    public void SpawnSingleTurretAuto(int towerID)
    {
        GameObject[] nodes =
            GameObject.FindGameObjectsWithTag("Node");

        foreach (GameObject nodeObject in nodes)
        {
            Node node = nodeObject.GetComponent<Node>();

            if (node != null && node.currentTurret == null)
            {
                SpawnSingleTurret(
                    node,
                    node.transform.position,
                    towerID
                );
                return;
            }
        }
    }

    public GameObject SpawnSingleTurret(
        Node targetNode,
        Vector3 pos,
        int towerID)
    {
        if (IsGameOver() ||
            targetNode == null ||
            targetNode.currentTurret != null ||
            DataManager.instance == null ||
            MoneyManager.instance == null)
        {
            return null;
        }

        if (!Stage1TutorialController.CanPlace(targetNode, towerID)) return null;

        TowerData data =
            DataManager.instance.towerTable.Find(
                x => x.ID == towerID
            );

        if (data == null || data.Place_Cost < 0)
            return null;

        GameObject prefab = GetTurretPrefab(towerID);

        // 결제 전에 생성 가능 여부 확인
        if (prefab == null ||
            prefab.GetComponent<Turret>() == null)
        {
            return null;
        }

        if (Stage1TutorialController.ShouldWaitForTutorial(gameObject.scene))
            Stage1TutorialController.PreparePracticeMoney(data.Place_Cost);
        if (!MoneyManager.instance.SpendMoney(data.Place_Cost))
            return null;

        Vector3 spawnCenterPos = targetNode.GetSpawnPosition();

        Vector3 finalSpawnPos = new Vector3(
            spawnCenterPos.x,
            targetNode.transform.position.y,
            spawnCenterPos.z
        );

        GameObject turret = Instantiate(
            prefab,
            finalSpawnPos,
            Quaternion.identity
        );

        targetNode.currentTurret = turret;

        Turret ts = turret.GetComponent<Turret>();
        ts.UpdateTowerStats(towerID);
        ts.parentNode = targetNode;
        ts.Deselect();

        TowerRotator rotator =
            FindFirstObjectByType<TowerRotator>();

        if (rotator != null)
            rotator.RegisterTower(turret.transform);

        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayPlaceSFX(
                GetTowerTypeIndex(towerID)
            );
        }

        Stage1TutorialController.NotifyTowerPlaced(targetNode, ts);
        return turret;
    }

    public void SellTurret(Node node, Turret currentTurret)
    {
        if (IsGameOver() ||
            !IsCurrentTower(node, currentTurret) ||
            DataManager.instance == null ||
            MoneyManager.instance == null)
        {
            return;
        }

        if (!Stage1TutorialController.CanSell(currentTurret)) return;

        if (WasProcessedThisFrame(node))
            return;

        TowerData data =
            DataManager.instance.towerTable.Find(
                x => x.ID == currentTurret.towerID
            );

        if (data == null || data.Sell_Price < 0)
            return;

        lastActionFrames[node] = Time.frameCount;

        currentTurret.Deselect();

        if (TurretControlSystem.instance != null &&
            TurretControlSystem.instance.selectedTurret ==
            currentTurret)
        {
            TurretControlSystem.instance.selectedTurret = null;
        }

        if (TowerInterface.Instance != null)
            TowerInterface.Instance.CloseUI();

        node.currentTurret = null;

        MoneyManager.instance.AddMoney(data.Sell_Price);

        currentTurret.gameObject.SetActive(false);
        Destroy(currentTurret.gameObject);
        Stage1TutorialController.NotifyTowerSold(node);
    }
}