using UnityEngine;
using UnityEngine.EventSystems;

public class CenterTowerClick : MonoBehaviour
{
    [Header("설치 가능한 타일 그룹 (TowerTiles)")]
    public GameObject towerTiles;

    [Header("회전대 확인")]
    [Tooltip("TowerTiles와 그 Node들이 이 TowerRotator 아래에 있어야 회전이 함께 적용됩니다.")]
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
        {
            Debug.LogWarning(
                "[CenterTowerClick] TowerTiles가 TowerRotator의 자식이 아닙니다. " +
                "이펙트는 지정한 TowerRotator를 따르게 하지만 설치 타일 자체는 함께 회전하지 않을 수 있습니다.",
                this);
        }
    }

    private void Start()
    {
        isOpen = false;
        SetTilesVisible(false);
    }

    private void OnMouseDown()
    {
        // 기존 UI Backdrop 예외 처리와 동일하게 UI 위 클릭을 무조건 막지는 않습니다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // 프로젝트의 UI 입력 차단 정책이 필요하면 여기에서 별도로 처리합니다.
        }

        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen)
            return;

        isOpen = !isOpen;
        SetTilesVisible(isOpen);
    }

    private void SetTilesVisible(bool visible)
    {
        if (towerTiles == null)
            return;

        // 그룹이 비활성화되어 있어도 설치된 Node를 찾아 이펙트를 회전대로 이전.
        // TowerTiles를 끈 뒤에도 타워 이펙트가 꺼지지 않도록 합니다.
        Node[] nodes = towerTiles.GetComponentsInChildren<Node>(true);
        foreach (Node node in nodes)
        {
            if (node == null || node.currentTurret == null)
                continue;

            node.AttachEffectToTowerRotation(towerRotator);
        }

        if (!visible)
        {
            towerTiles.SetActive(false);
        }
        else
        {
            towerTiles.SetActive(true);

            // 빈 타일은 클릭 가능, 설치된 타일은 숨김.
            // Node가 꺼져도 설치된 이펙트는 회전대의 자식이므로 유지됩니다.
            foreach (Node node in nodes)
            {
                if (node == null) continue;

                bool available = node.currentTurret == null;
                node.gameObject.SetActive(available);

                if (available)
                    node.ShowTileEffect();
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
