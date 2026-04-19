using UnityEngine;

public class NodeManager : MonoBehaviour
{
    void Update()
    {
        // 마우스 왼쪽 버튼 클릭 감지
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            // 레이캐스트가 콜라이더에 부딪혔을 때
            if (Physics.Raycast(ray, out hit))
            {
                // 부딪힌 물체의 부모가 이 매니저(GameObject)인지 확인
                if (hit.transform.parent == this.transform)
                {
                    GameObject targetNode = hit.transform.gameObject;
                    BuildTurretOnNode(targetNode);
                }
            }
        }
    }

    void BuildTurretOnNode(GameObject node)
    {
        // 중복 설치 방지: 이미 자식(타워)이 있다면 리턴
        if (node.transform.childCount > 0) return;

        if (BuildManager.instance == null) return;

        GameObject turretToBuild = BuildManager.instance.GetTurretToBuild();
        if (turretToBuild == null) return;

        // 소환 위치 계산 (노드 중심에서 살짝 위)
        Vector3 spawnPos = node.transform.position + new Vector3(0, 0.5f, 0);
        GameObject turret = Instantiate(turretToBuild, spawnPos, node.transform.rotation);

        // 생성된 타워를 노드의 자식으로 설정 (중복 체크 및 관리 용이)
        turret.transform.SetParent(node.transform);

        Debug.Log(node.name + "에 타워 설치 완료!");
    }
}
