using System.Collections;
using UnityEngine;
// 웨이브 하나당 정보를 담는 클래스
[System.Serializable]
public class Wave
{
    public GameObject enemyPrefab; // 이 웨이브에서 소환할 적
    public int count;              // 소환할 마릿수
    public float rate;             // 소환 간격 (초)
}

public class WaveSpawner : MonoBehaviour
{
    [Header("웨이브 설정")]
    public Wave[] waves;            // 인스펙터에서 설정할 웨이브 배열
    public Transform[] spawnPoints; // 이미지의 빨간 지점들 (랜덤 소환용)

    public float timeBetweenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    void Update()
    {
        // 모든 웨이브가 종료되면 실행 중단
        if (waveIndex >= waves.Length) return;

        if (countdown <= 0f)
        {
            StartCoroutine(SpawnWave());
            countdown = timeBetweenWaves;
        }

        countdown -= Time.deltaTime;
    }

    IEnumerator SpawnWave()
    {
        Wave currentWave = waves[waveIndex];

        for (int i = 0; i < currentWave.count; i++)
        {
            SpawnEnemy(currentWave.enemyPrefab);
            yield return new WaitForSeconds(currentWave.rate);
        }

        waveIndex++; // 다음 웨이브 준비
    }

    void SpawnEnemy(GameObject enemyPrefab)
    {
        if (enemyPrefab == null || spawnPoints.Length == 0) return;

        // 랜덤한 소환 지점 선택
        int spawnIndex = Random.Range(0, spawnPoints.Length);
        Instantiate(enemyPrefab, spawnPoints[spawnIndex].position, spawnPoints[spawnIndex].rotation);

        Debug.Log($"웨이브 {waveIndex + 1}: {enemyPrefab.name} 소환됨!");
    }
}
