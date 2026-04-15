using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance; // 이 줄이 반드시 있어야 함!

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogError("씬에 BuildManager가 두 개 이상입니다!");
            return;
        }
        instance = this;
    }

    public GameObject standardTurretPrefab; // 인스펙터에서 타워 프리팹을 넣는 곳

    public GameObject GetTurretToBuild()
    {
        return standardTurretPrefab;
    }
}
