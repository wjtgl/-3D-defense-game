using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    // 이동 스크립트(MonsterMovement)가 참조할 수 있도록 static으로 유지
    public static Transform[] path1Points;
    public static Transform[] path2Points;

    [Header("경로 부모 오브젝트")]
    public Transform path1Parent;
    public Transform path2Parent;

    [Header("랜덤 소환 설정 (테스트용)")]
    public GameObject[] enemyPrefabs;
    public Transform[] spawnPoints; // 0번: 경로1 시작점, 1번: 경로2 시작점

    [Header("웨이브 설정")]
    public float timeBetweenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    private LineRenderer lineRenderer;

    void Awake()
    {
        // 1. 경로 데이터 로드 및 초기화
        LoadPaths();

        // 2. 경로 시각화 (LineRenderer)
        SetupLineRenderer();

        Debug.Log($"<color=cyan><b>[Waypoints]</b></color> 경로 데이터 준비 완료. P1: {path1Points?.Length}, P2: {path2Points?.Length}");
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
            {
                // 선이 바닥에 묻히지 않게 Y축을 살짝 올림
                pathPositions[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
            }
            lineRenderer.SetPositions(pathPositions);
        }
        lineRenderer.startWidth = 0.3f;
        lineRenderer.endWidth = 0.3f;
    }

    void Update()
    {
        // countdown이 0이 되면 웨이브 시작
        if (countdown <= 0f)
        {
            StartCoroutine(SpawnWave());
            countdown = timeBetweenWaves;
        }
        countdown -= Time.deltaTime;
    }

    IEnumerator SpawnWave()
    {
        waveIndex++;
        // 웨이브 지수만큼 몬스터 마릿수 증가 (테스트용 로직)
        for (int i = 0; i < waveIndex; i++)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(0.5f);
        }
    }

    void SpawnEnemy()
    {
        if (enemyPrefabs.Length == 0 || spawnPoints.Length == 0) return;

        // 1. 소환할 경로 랜덤 선택 (0 또는 1)
        int randomPathIndex = Random.Range(0, spawnPoints.Length);
        Transform selectedSpawnPoint = spawnPoints[randomPathIndex];

        // 2. 적 프리팹 랜덤 선택
        int randomEnemyIndex = Random.Range(0, enemyPrefabs.Length);

        // 3. 소환
        GameObject enemyObj = Instantiate(enemyPrefabs[randomEnemyIndex], selectedSpawnPoint.position, selectedSpawnPoint.rotation);

        // 4. 컴포넌트 데이터 전달
        // [MonsterMovement]에게 어떤 길로 가야 할지 알려줌
        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null)
        {
            movement.pathIndex = randomPathIndex;
        }

        // [Enemy]는 Start()에서 스스로 DataManager를 찾아 ID에 맞는 데이터를 로드할 것입니다.
        Debug.Log($"<color=yellow>Spawn:</color> {enemyObj.name} -> Path {randomPathIndex + 1}");
    }
}