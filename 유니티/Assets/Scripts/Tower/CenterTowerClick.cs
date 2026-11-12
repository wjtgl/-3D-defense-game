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
        // 1. UI 위를 클릭한 경우 차단 (단, 에디터 환경 및 투명 패널 예외 처리 보완)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // 모바일 터치나 특정 UI 레이어에서 막히는 것 방지용 로그 (필요시 주석 해제)
            // return;
        }

        // 2. 이미 타워 설치 UI가 열려있는 상태라면 중심 타워 클릭 무시 (선택사항)
        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen)
            return;

        // 3. 토글 상태 전환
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

            // 자식 Node 중 이미 타워가 설치된 타일은 숨기고, 빈 타일만 활성화
            foreach (Node node in towerTiles.GetComponentsInChildren<Node>(true))
            {
                if (node != null)
                {
                    node.gameObject.SetActive(node.currentTurret == null);
                }
            }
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