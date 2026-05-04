using System.Collections;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject turret; // 해당 노드에 설치된 타워를 담는 변수

    void OnMouseDown()
    {
        // 1. BuildManager가 있는지 확인
        if (BuildManager.instance == null)
        {
            Debug.LogError("에러: 씬에 BuildManager가 없습니다.");
            return;
        }

        // 2. 이미 타워가 설치되어 있으면 중복 생성 방지
        if (turret != null)
        {
            Debug.Log("이미 타워가 설치되어 있습니다.");
            return;
        }

        // 3. BuildManager에서 생성할 타워 프리팹 가져오기
        GameObject turretToBuild = BuildManager.instance.GetTurretToBuild();
        if (turretToBuild == null)
        {
            Debug.LogError("에러: BuildManager에 타워 프리팹이 할당되지 않았습니다.");
            return;
        }

        // 4. 소환 위치 및 회전값 계산
        // X, Z 회전값을 0으로 고정하고 Y축 회전값만 사용
        Vector3 spawnPos = transform.position + new Vector3(0, 0.5f, 0);
        Quaternion spawnRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        // 5. 타워 생성
        turret = Instantiate(turretToBuild, spawnPos, spawnRotation);

        // 생성된 타워를 이 노드의 자식으로 설정 (위치 고정)
        turret.transform.SetParent(transform);

        Debug.Log("타워 설치 성공!");
    }
}
