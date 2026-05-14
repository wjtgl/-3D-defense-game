using UnityEngine;
using UnityEngine.EventSystems;

// CenterTower를 클릭했을 때 타일을 보이고 숨기는 스크립트
// CenterTower 오브젝트에 붙임 (Box Collider 필요)
public class CenterTowerClick : MonoBehaviour
{
    [Header("보이고 숨길 타일 그룹 (TowerTiles 오브젝트 연결)")]
    public GameObject towerTiles;

    // 현재 타일이 표시 중인지 여부
    private bool isOpen = false;

    void Start()
    {
        // 시작 시 타일 숨김
        SetTilesVisible(false);
    }

    // CenterTower 클릭 시 자동 호출 (Box Collider 필요)
    void OnMouseDown()
    {
        // UI 위를 클릭한 경우 무시
        if (EventSystem.current.IsPointerOverGameObject())
            return;

        // 배치 UI가 열려있는 중이면 클릭 무시
        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen)
            return;

        // 현재 상태 반전 (열려있으면 닫고, 닫혀있으면 열기)
        isOpen = !isOpen;
        SetTilesVisible(isOpen);
    }

    // 타일 표시/숨김 처리
    void SetTilesVisible(bool visible)
    {
        if (towerTiles != null)
            towerTiles.SetActive(visible);
    }

    // 외부에서 타일 닫기 호출 (배치 완료/취소/UI 닫기 시)
    public void CloseTiles()
    {
        isOpen = false;
        SetTilesVisible(false);
    }
}