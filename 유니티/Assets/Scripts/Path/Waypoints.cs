using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }
    public static Transform[] path1Points = new Transform[0];
    public static Transform[] path2Points = new Transform[0];

    [Header("경로 부모 오브젝트")]
    public Transform path1Parent;
    public Transform path2Parent;

    [Header("적 스폰 설정")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints;

    private LineRenderer lineRenderer;

    void Awake()
    {
        Instance = this;
        LoadPaths();
        SetupLineRenderer();
    }

    // 경로 인덱스 기반 적 스폰 (WaveManager에서 호출)
    public void SpawnEnemy(int enemyId, int pathIndex)
    {
        GameObject targetPrefab = null;
        foreach (GameObject prefab in enemyPrefabs)
        {
            Enemy e = prefab.GetComponent<Enemy>();
            if (e != null && e.enemyID == enemyId) { targetPrefab = prefab; break; }
        }
        if (targetPrefab == null && enemyPrefabs.Length > 0) targetPrefab = enemyPrefabs[0];
        if (targetPrefab == null) return;

        int clampedPath = Mathf.Clamp(pathIndex, 0, spawnPoints.Length - 1);
        GameObject enemyObj = Instantiate(targetPrefab, spawnPoints[clampedPath].position, spawnPoints[clampedPath].rotation);
        enemyObj.GetComponent<Enemy>().enemyID = enemyId;
        enemyObj.GetComponent<MonsterMovement>().pathIndex = clampedPath;
    }

    void LoadPaths()
    {
        if (path1Parent != null)
        {
            path1Points = new Transform[path1Parent.childCount];
            for (int i = 0; i < path1Points.Length; i++) path1Points[i] = path1Parent.GetChild(i);
        }
        if (path2Parent != null)
        {
            path2Points = new Transform[path2Parent.childCount];
            for (int i = 0; i < path2Parent.childCount; i++) path2Points[i] = path2Parent.GetChild(i);
        }
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null && path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pos = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++)
                pos[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            lineRenderer.SetPositions(pos);
        }
    }
}