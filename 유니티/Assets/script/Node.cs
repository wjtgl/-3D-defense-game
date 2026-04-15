using System.Collections;
using UnityEngine;

public class Node : MonoBehaviour
{
    private GameObject turret;

    void OnMouseDown()
    {
        Debug.Log(gameObject.name + " 클릭됨!");

        // 1. 매니저가 없는 경우
        if (BuildManager.instance == null)
        {
            Debug.LogError("에러: BuildManager 인스턴스가 씬에 없습니다!");
            return;
        }

        if (turret != null) return;

        // 2. 프리팹이 연결 안 된 경우
        GameObject turretToBuild = BuildManager.instance.GetTurretToBuild();
        if (turretToBuild == null)
        {
            Debug.LogError("에러: BuildManager 인스펙터에 타워 프리팹을 드래그해서 넣으세요!");
            return;
        }

        // 3. 소환 시도
        turret = Instantiate(turretToBuild, transform.position, transform.rotation);
        Debug.Log("타워 설치 성공!");
    }
}
