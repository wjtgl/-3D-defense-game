using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Transform[] points;

    [Header("Wave Settings")]
    public GameObject[] enemyPrefabs;
    public Transform spawnPoint;
    public float timeBetweeenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    private LineRenderer lineRenderer;

    void Awake()
    {
        // 1. 자식 오브젝트들을 points 배열에 담기
        points = new Transform[transform.childCount];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = transform.GetChild(i);
        }

        // 2. 경로 선(Line) 그리기 설정
        SetupLineRenderer();

        Debug.Log("길 데이터 및 선 표시 준비 완료: " + points.Length + "개");
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();

        // 점이 2개 이상일 때만 선을 그립니다.
        if (points.Length >= 2)
        {
            lineRenderer.positionCount = points.Length;
            Vector3[] pathPositions = new Vector3[points.Length];

            for (int i = 0; i < points.Length; i++)
            {
                // 선이 바닥에 묻히지 않도록 Y축을 0.2f 정도 살짝 띄웁니다.
                pathPositions[i] = new Vector3(points[i].position.x, 0.2f, points[i].position.z);
            }

            lineRenderer.SetPositions(pathPositions);
        }

        // 선의 굵기 조절 (원하는 굵기로 수정 가능)
        lineRenderer.startWidth = 0.3f;
        lineRenderer.endWidth = 0.3f;

        // 선이 부드럽게 보이도록 설정
        lineRenderer.useWorldSpace = true;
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
        if (enemyPrefabs.Length == 0 || spawnPoint == null) return;

        int randomIndex = Random.Range(0, enemyPrefabs.Length);
        Instantiate(enemyPrefabs[randomIndex], spawnPoint.position, spawnPoint.rotation);
        Debug.Log("몬스터 소환 완료!");
    }
}
