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

    [Header("★ 스테이지 클리어 UI 및 캔버스 제어")]
    public GameObject gameplayUI;   // 평소 게임 중 보이다가 클리어 시 꺼질 인게임 캔버스/패널
    public GameObject stageClearUI; // 클리어했을 때 화면에 짠! 하고 나타날 클리어 UI 캔버스/패널

    private List<WaveData> myStageWaves = new List<WaveData>();
    private LineRenderer lineRenderer;

    void Awake()
    {
        LoadPaths();
        SetupLineRenderer();
    }

    void Start()
    {
        // 게임이 시작될 때는 클리어 UI를 안전하게 꺼둡니다.
        if (stageClearUI != null) stageClearUI.SetActive(false);
        if (gameplayUI != null) gameplayUI.SetActive(true);

        // 게임 속도 정상화 (이전 판에서 정지되었을 경우 대비)
        Time.timeScale = 1f;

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

        // ──────────────────────────────────────────────────────────
        // ★ [여기가 핵심입니다] 모든 웨이브를 버티고 클리어한 순간 가동
        // ──────────────────────────────────────────────────────────

        // 1. 기존 인게임 UI 및 이미지 출력 정지(숨김)
        if (gameplayUI != null)
        {
            gameplayUI.SetActive(false);
        }

        // 2. 스테이지 클리어 UI 작동(활성화)
        if (stageClearUI != null)
        {
            stageClearUI.SetActive(true);
        }

        // 3. 몬스터 공격이나 타워 동작이 뒤에서 계속 움직이지 않도록 게임 시스템 물리 정지
        Time.timeScale = 0f;

        // GameManager의 기존 클리어 트리거 실행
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