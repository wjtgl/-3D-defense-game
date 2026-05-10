using UnityEngine;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject currentTurret; // 현재 설치된 타워 저장

    // 이제 spawnPoint 없이 본인의 위치를 반환
    public Vector3 GetSpawnPosition()
    {
        return transform.position;
    }
}