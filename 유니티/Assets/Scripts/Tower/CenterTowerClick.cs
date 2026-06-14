using UnityEngine;
using UnityEngine.EventSystems;

public class CenterTowerClick : MonoBehaviour
{
    [Header("보이고 숨길 타일 그룹 (TowerTiles 오브젝트 연결)")]
    public GameObject towerTiles;

    private bool isOpen = false;

    void Start()
    {
        SetTilesVisible(false);
    }

    void OnMouseDown()
    {
        if (EventSystem.current.IsPointerOverGameObject())
            return;

        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen)
            return;

        isOpen = !isOpen;
        SetTilesVisible(isOpen);
    }

    void SetTilesVisible(bool visible)
    {
        if (towerTiles == null) return;

        // 타일 그룹 전체를 켜고, 자식 노드별로 타워 설치 여부에 따라 개별 제어
        if (visible)
        {
            towerTiles.SetActive(true);

            // 자식 Node 중 이미 타워가 설치된 타일은 숨김
            foreach (Node node in towerTiles.GetComponentsInChildren<Node>(true))
                node.gameObject.SetActive(node.currentTurret == null);
        }
        else
        {
            towerTiles.SetActive(false);
        }
    }

    public void CloseTiles()
    {
        isOpen = false;
        SetTilesVisible(false);
    }
}