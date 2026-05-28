using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Transform[] path1Points;
    public static Transform[] path2Points;

    [Header("경로 부모 오브젝트")]
    public Transform path1Parent;
    public Transform path2Parent;

    [Header("적 프리팹 리스트 (인스펙터에 에너미 프리팹 전체 드래그)")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints; // 0번: 1번길 스폰, 1번: 2번길 스폰

    private List<WaveData> myStageWaves = new List<WaveData>();
    private LineRenderer lineRenderer;

    void Awake()
    {
        LoadPaths();
        SetupLineRenderer();
    }

    void Start()
    {
        Invoke("StartWaveSystem", 0.15f);
    }

    void StartWaveSystem()
    {
        if (DataManager.instance == null || GameManager.instance == null) return;

        int stageID = GameManager.instance.currentStageID;
        myStageWaves = DataManager.instance.waveTable.FindAll(x => x.Stage_ID == stageID);
        myStageWaves.Sort((a, b) => a.ID.CompareTo(b.ID));

        if (myStageWaves.Count > 0) StartCoroutine(WaveMasterLoop());
    }

    IEnumerator WaveMasterLoop()
    {
        yield return new WaitForSeconds(1.5f);

        for (int i = 0; i < myStageWaves.Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;

            WaveData wave = myStageWaves[i];
            GameManager.instance.currentWaveIndex = i + 1;

            yield return new WaitForSeconds(wave.Wave_Intermission);

            if (GameManager.instance.isGameOver) yield break;

            yield return StartCoroutine(SpawnSequence(wave));
        }
        GameManager.instance.TriggerStageClear();
    }

    IEnumerator SpawnSequence(WaveData wave)
    {
        int pathIndex = Mathf.Clamp(wave.Wave_Type - 1, 0, spawnPoints.Length - 1);
        for (int i = 0; i < wave.Enemy_Count; i++)
        {
            if (GameManager.instance.isGameOver) yield break;
            SpawnEnemyByID(wave.Enemy_ID, pathIndex);
            yield return new WaitForSeconds(wave.Spawn_Interval);
        }
    }

    void SpawnEnemyByID(int enemyId, int pathIndex)
    {
        GameObject targetPrefab = null;
        foreach (GameObject prefab in enemyPrefabs)
        {
            Enemy enemyScript = prefab.GetComponent<Enemy>();
            if (enemyScript != null && enemyScript.enemyID == enemyId)
            {
                targetPrefab = prefab;
                break;
            }
        }

        if (targetPrefab == null && enemyPrefabs.Length > 0) targetPrefab = enemyPrefabs[0];
        if (targetPrefab == null) return;

        Transform spawnPoint = spawnPoints[pathIndex];
        GameObject enemyObj = Instantiate(targetPrefab, spawnPoint.position, spawnPoint.rotation);

        Enemy enemy = enemyObj.GetComponent<Enemy>();
        if (enemy != null) enemy.enemyID = enemyId;

        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null) movement.pathIndex = pathIndex;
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
            for (int i = 0; i < path2Points.Length; i++) path2Points[i] = path2Parent.GetChild(i);
        }
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pathPositions = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++)
                pathPositions[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            lineRenderer.SetPositions(pathPositions);
        }
        lineRenderer.startWidth = 0.3f; lineRenderer.endWidth = 0.3f;
    }
}