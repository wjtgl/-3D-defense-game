using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : 맵의 주행 선로(웨이포인트) 트랙 로드, 시각적 라인 렌더링, 적 실물 인스턴스 스폰 총괄 매니저
[RequireComponent(typeof(LineRenderer))]
public class Waypoints : MonoBehaviour
{
    public static Waypoints Instance { get; private set; }

    // static 배열은 다시하기 시 자동 초기화가 안 되므로 LoadPaths()에서 확실하게 클리닝 처리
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
        // ★ [다시하기 타이밍 완치선]: 싱글톤 인스턴스 주소를 확실하게 새 오브젝트로 오버라이드 락온합니다.
        Instance = this;

        LoadPaths();
        SetupLineRenderer();
    }

    // ★ [신규 추가]: 다시하기나 씬 전환으로 인해 이 오브젝트가 파괴될 때 
    // 메모리에 박혀있던 정적 인스턴스 주소를 깨끗하게 null 처리하여 다음 판에 유령 주소가 복사되는 것을 원천 차단합니다.
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// ★ [WaveManager 연동용 신규 추가]: 
    /// 다시하기 초고속 로딩 시 WaveManager가 이 함수를 수동 호출하여 0프레임만에 싱글톤 다리를 즉시 재연결합니다.
    /// </summary>
    public void ForceResetInstance()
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
            if (prefab == null) continue;
            Enemy e = prefab.GetComponent<Enemy>();
            if (e != null && e.enemyID == enemyId) { targetPrefab = prefab; break; }
        }
        if (targetPrefab == null && enemyPrefabs.Length > 0) targetPrefab = enemyPrefabs[0];
        if (targetPrefab == null) return;

        int clampedPath = Mathf.Clamp(pathIndex, 0, spawnPoints.Length - 1);

        // 지정된 스폰 포인트 레일 입구 좌표에 정직하게 생성
        GameObject enemyObj = Instantiate(targetPrefab, spawnPoints[clampedPath].position, spawnPoints[clampedPath].rotation);

        Enemy enemyScript = enemyObj.GetComponent<Enemy>();
        if (enemyScript != null) enemyScript.enemyID = enemyId;

        MonsterMovement movementScript = enemyObj.GetComponent<MonsterMovement>();
        if (movementScript != null) movementScript.pathIndex = clampedPath;
    }

    /// <summary>
    /// ★ [다시하기 버그 격파 핵심 구역]: 이전 판의 유령 주소를 싹 지우고 새 씬의 하이러키를 완벽 매핑합니다.
    /// </summary>
    void LoadPaths()
    {
        // 1. static 데이터 찌꺼기 청소 (태초의 상태로 소독)
        path1Points = new Transform[0];
        path2Points = new Transform[0];

        // 2. 새로운 씬의 1번 노선 트랙 로드
        if (path1Parent != null)
        {
            path1Points = new Transform[path1Parent.childCount];
            for (int i = 0; i < path1Points.Length; i++)
            {
                path1Points[i] = path1Parent.GetChild(i);
            }
        }

        // 3. 새로운 씬의 2번 노선 트랙 로드
        if (path2Parent != null)
        {
            path2Points = new Transform[path2Parent.childCount];
            for (int i = 0; i < path2Parent.childCount; i++)
            {
                path2Points[i] = path2Parent.GetChild(i);
            }
        }

        Debug.Log("<color=lime><b>[Waypoints]</b></color> 다시하기 경로 초기화 및 새 레일 트랙 로드 완수!");
    }

    void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null && path1Points != null && path1Points.Length >= 2)
        {
            lineRenderer.positionCount = path1Points.Length;
            Vector3[] pos = new Vector3[path1Points.Length];
            for (int i = 0; i < path1Points.Length; i++)
            {
                if (path1Points[i] != null)
                {
                    pos[i] = new Vector3(path1Points[i].position.x, 0.2f, path1Points[i].position.z);
                }
            }
            lineRenderer.SetPositions(pos);
        }
    }
}