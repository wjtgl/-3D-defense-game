using UnityEngine;

public class Shop : MonoBehaviour
{
    [Header("이 버튼이 소환할 타워의 시작 ID")]
    // Purge 버튼에는 10000, Quantum Pill 버튼에는 10003을 넣으세요.
    public int towerToSpawnID = 10000;

    public void OnClickSpawnSingleTurret()
    {
        if (BuildManager.instance != null)
        {
            // BuildManager에 있는 자동 소환 함수 호출
            BuildManager.instance.SpawnSingleTurretAuto(towerToSpawnID);
        }
        else
        {
            Debug.LogError("BuildManager 인스턴스를 찾을 수 없습니다!");
        }
    }
}