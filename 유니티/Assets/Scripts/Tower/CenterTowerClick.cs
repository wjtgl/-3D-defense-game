using UnityEngine;
using UnityEngine.EventSystems;

public class CenterTowerClick : MonoBehaviour
{
    [Header("설치 가능한 타일 그룹 (TowerTiles)")]
    public GameObject towerTiles;
    [Header("회전대 확인")]
    public TowerRotator towerRotator;
    [Header("디버그")]
    public bool showDebugLog = true;
    private bool isOpen;

    private void Awake()
    {
        if (towerRotator == null)
            towerRotator = GetComponentInParent<TowerRotator>(true);
        if (towerRotator == null && towerTiles != null)
            towerRotator = towerTiles.GetComponentInParent<TowerRotator>(true);
        if (towerTiles != null && towerRotator != null &&
            !towerTiles.transform.IsChildOf(towerRotator.transform))
            Debug.LogWarning("[CenterTowerClick] TowerTiles를 TowerRotator의 자식으로 배치하세요.", this);
    }

    private void Start()
    {
        isOpen = false;
        SetTilesVisible(false);
    }

    private void OnMouseDown()
    {
        if (!Stage1TutorialController.CanOpenBase(this)) return;
        // 기존 프로젝트 정책: 투명 UI Backdrop은 월드 클릭을 막지 않습니다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) { }
        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen) return;
        isOpen = !isOpen;
        SetTilesVisible(isOpen);
        if (isOpen && towerTiles != null && towerTiles.activeInHierarchy)
            Stage1TutorialController.NotifyBaseOpened(this);
    }

    // 튜토리얼 컨트롤러의 모델 클릭 판정에서 호출합니다.
    public void OpenTilesForTutorial()
    {
        if (!Stage1TutorialController.ShouldWaitForTutorial(gameObject.scene) ||
            !Stage1TutorialController.CanOpenBase(this) || towerTiles == null) return;
        isOpen = true;
        SetTilesVisible(true);
        if (towerTiles.activeInHierarchy)
            Stage1TutorialController.NotifyBaseOpened(this);
    }

    private void SetTilesVisible(bool visible)
    {
        if (towerTiles == null) return;
        Node[] nodes = towerTiles.GetComponentsInChildren<Node>(true);
        foreach (Node node in nodes)
        {
            if (node == null || node.currentTurret == null) continue;
            node.AttachEffectToTowerRotation(towerRotator);
        }
        if (!visible) towerTiles.SetActive(false);
        else
        {
            towerTiles.SetActive(true);
            foreach (Node node in nodes)
            {
                if (node == null) continue;
                bool available = node.currentTurret == null;
                node.gameObject.SetActive(available);
                if (available) node.ShowTileEffect();
            }
        }
        if (showDebugLog)
            Debug.Log($"[CenterTowerClick] 설치 타일 {(visible ? "표시" : "숨김")}, 오브젝트={towerTiles.name}", this);
    }

    public void CloseTiles()
    {
        isOpen = false;
        SetTilesVisible(false);
    }
}
