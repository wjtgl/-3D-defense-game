using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject currentTurret; // 현재 설치된 타워 저장

    public Vector3 GetSpawnPosition()
    {
        return transform.position;
    }

    // 타일 클릭 시 타워 설치 UI 열기
    void OnMouseDown()
    {
        // UI 위를 클릭한 경우 무시
        if (EventSystem.current.IsPointerOverGameObject())
            return;

        // 이미 타워가 설치된 타일이면 무시
        if (currentTurret != null)
            return;

        TowerPlaceUI.Instance.OpenUI(this);
    }
}