using UnityEngine;

public class Shop : MonoBehaviour
{
    // UI 버튼에 연결할 메서드
    public void OnClickSpawnSingleTurret()
    {
        if (BuildManager.instance != null)
        {
            BuildManager.instance.SpawnSingleTurret();
        }
    }
}
