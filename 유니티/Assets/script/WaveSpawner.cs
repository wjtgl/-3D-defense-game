using System.Collections;
using UnityEngine;
// 웨이브 하나당 정보를 담는 클래스
[System.Serializable]
public class Wave
{
    public GameObject enemyPrefab; // 소환할 적
    public int count;              // 소환할 마릿수
    public float rate;             // 소환 간격
}

public class WaveSpawner : MonoBehaviour
{
    public GameObject[] enemyPrefabs; // 랜덤 소환할 적들
    public Transform spawnPoint;     // 소환 위치
    public float timeBetweeenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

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
        if (enemyPrefabs.Length == 0) return;

        Debug.Log("몬스터 소환 시도 중!");
        int randomIndex = Random.Range(0, enemyPrefabs.Length);
        Instantiate(enemyPrefabs[randomIndex], spawnPoint.position, spawnPoint.rotation);
    }
}

