using UnityEngine;

public class Shop : MonoBehaviour
{
    // 상점의 타워 버튼에 연결할 함수
    public void OnClickSpawnSingleTurret()
    {
        if (BuildManager.instance != null)
        {
            // 인자(targetNode)가 없는 함수를 호출하여 빈 자리에 자동 소환합니다.
            BuildManager.instance.SpawnSingleTurret();
        }
        else
        {
            Debug.LogError("BuildManager 인스턴스를 찾을 수 없습니다!");
        }
    }
}