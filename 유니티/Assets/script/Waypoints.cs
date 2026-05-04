using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    // 두 개의 경로를 별도로 관리하기 위한 정적 배열
    public static Transform[] path1Points;
    public static Transform[] path2Points;

    [Header("경로 1, 2 부모 설정")]
    public Transform path1Parent;
    public Transform path2Parent;

    [Header("랜덤 소환 설정")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints; // 0번 위치(경로 1), 1번 위치(경로 2)

    public float timeBetweeenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    private LineRenderer lineRenderer;

    void Awake()
    {
        // 1. 경로 1 데이터 로드
        if (path1Parent != null)
        {
            path1Points = new Transform[path1Parent.childCount];
            for (int i = 0; i < path1Points.Length; i++)
            {
                path1Points[i] = path1Parent.GetChild(i);
            }
        }

        // 2. 경로 2 데이터 로드
        if (path2Parent != null)
        {
            path2Points = new Transform[path2Parent.childCount];
            for (int i = 0; i < path2Points.Length; i++)
            {
                path2Points[i] = path2Parent.GetChild(i);
            }
        }

        // 3. 경로 선 그리기 (기본적으로 경로 1의 선을 그려줌)
        SetupLineRenderer();

        Debug.Log($"길 데이터 준비 완료. Path1: {path1Points?.Length}개, Path2: {path2Points?.Length}개");
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pathPositions = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++)
            {
                pathPositions[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            }
            lineRenderer.SetPositions(pathPositions);
        }
        lineRenderer.startWidth = 0.3f;
        lineRenderer.endWidth = 0.3f;
    }

    void Update()
    {
        if (countdown <= 0f)
        {
            StartCoroutine(SpawnWave());
            countdown = timeBetweeenWaves;
        }
        countdown -= Time.deltaTime;
    }

    IEnumerator SpawnWave()
    {
        waveIndex++;
        for (int i = 0; i < waveIndex; i++)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(0.5f);
        }
    }

    void SpawnEnemy()
    {
        if (enemyPrefabs.Length == 0 || spawnPoints.Length == 0) return;

        // ★ 랜덤 로직: 소환 지점 배열 중 하나를 무작위로 선택 (0 또는 1)
        int randomSpawnIndex = Random.Range(0, spawnPoints.Length);
        Transform selectedSpawnPoint = spawnPoints[randomSpawnIndex];

        // 적 종류도 랜덤 선택
        int randomEnemyIndex = Random.Range(0, enemyPrefabs.Length);

        // 생성
        GameObject enemyObj = Instantiate(enemyPrefabs[randomEnemyIndex], selectedSpawnPoint.position, selectedSpawnPoint.rotation);

        // 생성된 몬스터에게 경로 인덱스(0 또는 1)를 전달
        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null)
        {
            movement.pathIndex = randomSpawnIndex;
        }

        Debug.Log($"{selectedSpawnPoint.name} 지점(경로 {randomSpawnIndex + 1})에서 몬스터 소환!");
    }
}
