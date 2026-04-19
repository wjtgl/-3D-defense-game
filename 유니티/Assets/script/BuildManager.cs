using UnityEngine;

public class BuildManager : MonoBehaviour
{
    public static BuildManager instance;

    void Awake()
    {
        if (instance != null) return;
        instance = this;
    }

    public GameObject standardTurretPrefab; // 인스펙터에서 타워 프리팹 연결

    public GameObject GetTurretToBuild()
    {
        return standardTurretPrefab;
    }
}
