using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    [Header("소환할 타워 프리팹")]
    public GameObject standardTurretPrefab;

    void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    // ★ 버튼 클릭 시 호출할 단일 소환 함수
    public void SpawnSingleTurret()
    {
        // 1. "Node" 태그를 가진 모든 오브젝트 찾기
        GameObject[] nodes = GameObject.FindGameObjectsWithTag("Node");

        // 2. 비어있는 첫 번째 노드를 찾아 타워 1개 소환
        foreach (GameObject node in nodes)
        {
            Transform nodeTransform = node.transform;

            // 이미 타워가 설치되어 있다면 다음 노드로 넘어감
            if (nodeTransform.childCount > 0) continue;

            // 소환 위치 계산
            Vector3 spawnPos = nodeTransform.position + new Vector3(0, 0.5f, 0);

            // 타워 소환
            GameObject turret = Instantiate(standardTurretPrefab, spawnPos, nodeTransform.rotation);

            // 노드를 부모로 설정
            turret.transform.SetParent(nodeTransform);

            Debug.Log(nodeTransform.name + "에 타워 소환 완료!");
            return; // 1개만 소환하고 함수 종료
        }

        Debug.LogWarning("빈 노드가 없거나 모든 노드에 타워가 설치되어 있습니다!");
    }

    public GameObject GetTurretToBuild()
    {
        return standardTurretPrefab;
    }
}
