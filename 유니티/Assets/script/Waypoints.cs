using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Transform[] points;

    [Header("랜덤 소환 설정")]
    public GameObject[] enemyPrefabs;
    // ★ 인스펙터에서 이미지의 빨간 원 지점(오브젝트)들을 이곳에 드래그해서 넣으세요.
    public Transform[] spawnPoints;

    public float timeBetweeenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    private LineRenderer lineRenderer;

    void Awake()
    {
        // 1. 경로 데이터 로드
        points = new Transform[transform.childCount];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = transform.GetChild(i);
        }

        // 2. 경로 선 그리기
        SetupLineRenderer();

        Debug.Log($"길 데이터 준비 완료. 소환 지점 수: {spawnPoints.Length}");
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (points.Length >= 2)
        {
            lineRenderer.positionCount = points.Length;
            Vector3[] pathPositions = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                pathPositions[i] = new Vector3(points[i].position.x, 0.2f, points[i].position.z);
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

        // ★ 랜덤 로직: 소환 지점 배열 중 하나를 무작위로 선택
        int randomSpawnIndex = Random.Range(0, spawnPoints.Length);
        Transform selectedSpawnPoint = spawnPoints[randomSpawnIndex];

        // 적 종류도 랜덤 선택
        int randomEnemyIndex = Random.Range(0, enemyPrefabs.Length);

        // 생성
        Instantiate(enemyPrefabs[randomEnemyIndex], selectedSpawnPoint.position, selectedSpawnPoint.rotation);

        Debug.Log($"{selectedSpawnPoint.name} 지점에서 몬스터 소환!");
    }
}
