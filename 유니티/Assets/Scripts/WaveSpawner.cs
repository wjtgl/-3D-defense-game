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
    public Wave[] waves;
    public Transform[] spawnPoints; // 0번, 1번 소환 지점 (이미지의 양쪽 끝)

    public float timeBetweenWaves = 5f;
    private float countdown = 2f;
    private int waveIndex = 0;

    void Update()
    {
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

        waveIndex++;
    }

    void SpawnEnemy(GameObject prefab)
    {
        if (prefab == null || spawnPoints.Length == 0) return;

        // 소환 위치 2곳 중 랜덤 선택
        int spawnIndex = Random.Range(0, spawnPoints.Length);

        GameObject enemyObj = Instantiate(prefab, spawnPoints[spawnIndex].position, spawnPoints[spawnIndex].rotation);

        // 생성된 몬스터에게 경로 번호 부여
        MonsterMovement movement = enemyObj.GetComponent<MonsterMovement>();
        if (movement != null)
        {
            movement.pathIndex = spawnIndex; // 0번 위치면 0번 경로, 1번 위치면 1번 경로
        }

        Debug.Log($"소환 지점 {spawnIndex}에서 적 소환 완료!");
    }
}
