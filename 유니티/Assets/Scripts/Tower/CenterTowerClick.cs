using UnityEngine;
using UnityEngine.EventSystems;

public class CenterTowerClick : MonoBehaviour
{
    [Header("���̰� ���� Ÿ�� �׷� (TowerTiles ������Ʈ ����)")]
    public GameObject towerTiles;

    private bool isOpen = false;

    void Start()
    {
        SetTilesVisible(false);
    }

    void OnMouseDown()
    {
        // 1. UI ���� Ŭ���� ��� ���� (��, ������ ȯ�� �� ���� �г� ���� ó�� ����)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // ����� ��ġ�� Ư�� UI ���̾�� ������ �� ������ �α� (�ʿ�� �ּ� ����)
            // return;
        }

        // 2. �̹� Ÿ�� ��ġ UI�� �����ִ� ���¶�� �߽� Ÿ�� Ŭ�� ���� (���û���)
        if (TowerPlaceUI.Instance != null && TowerPlaceUI.Instance.IsUIOpen)
            return;

        // 3. ��� ���� ��ȯ
        isOpen = !isOpen;
        SetTilesVisible(isOpen);
    }

    void SetTilesVisible(bool visible)
    {
        if (towerTiles == null) return;

        // Ÿ�� �׷� ��ü�� �Ѱ�, �ڽ� ��庰�� Ÿ�� ��ġ ���ο� ���� ���� ����
        if (visible)
        {
            towerTiles.SetActive(true);

            // �ڽ� Node �� �̹� Ÿ���� ��ġ�� Ÿ���� �����, �� Ÿ�ϸ� Ȱ��ȭ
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