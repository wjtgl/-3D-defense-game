using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class LightningZapper : MonoBehaviour
{
    [Header("타겟 설정")]
    public Transform target;

    [Header("전기 퀄리티 설정")]
    public int branchCount = 3;
    public int segments = 15;

    [Header("🌟 전기 속도 설정")]
    [Tooltip("전기가 지글거리며 모양이 바뀌는 주기(초)입니다. 값이 클수록 천천히 움직입니다. (0.02 ~ 0.1 추천)")]
    public float updateInterval = 0.05f;

    [Header("전기 모양 설정")]
    public float coreJitter = 0.1f;
    public float branchSpread = 0.2f;

    private LineRenderer coreLine;
    private List<LineRenderer> branchLines = new List<LineRenderer>();

    // 위치 및 랜덤 오차값을 기억해둘 배열들
    private Vector3[] corePositions;
    private Vector3[] coreOffsets;
    private List<Vector3[]> branchOffsets = new List<Vector3[]>();

    private float timer;

    void Awake()
    {
        coreLine = GetComponent<LineRenderer>();
        coreLine.positionCount = segments;
        corePositions = new Vector3[segments];
        coreOffsets = new Vector3[segments];

        for (int i = 0; i < branchCount; i++)
        {
            GameObject branchObj = new GameObject("BranchLine_" + i);
            branchObj.transform.SetParent(transform);

            LineRenderer branchLr = branchObj.AddComponent<LineRenderer>();
            branchLr.positionCount = segments;

            branchLr.material = coreLine.material;
            branchLr.textureMode = coreLine.textureMode;

            branchLr.startWidth = coreLine.startWidth * 0.3f;
            branchLr.endWidth = coreLine.endWidth * 0.3f;

            branchLr.generateLightingData = false;
            branchLr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            branchLines.Add(branchLr);
            branchOffsets.Add(new Vector3[segments]);
        }

        // 게임 시작할 때 최초 1회 전기 모양 생성
        GenerateNewOffsets();
    }

    void Update()
    {
        if (target == null)
        {
            coreLine.enabled = false;
            foreach (var b in branchLines) b.enabled = false;
            return;
        }

        coreLine.enabled = true;
        foreach (var b in branchLines) b.enabled = true;

        // 🌟 핵심 타이머 로직: 설정한 시간이 지났을 때만 전기 모양(오차값)을 새로 바꿉니다.
        timer += Time.deltaTime;
        if (timer >= updateInterval)
        {
            GenerateNewOffsets();
            timer = 0f; // 타이머 초기화
        }

        // 매 프레임 타겟의 현재 위치를 따라가며 전기를 화면에 그려줍니다.
        DrawLightningBeam();
    }

    // 전기가 꺾이는 뼈대 모양(오차값)을 새로 생성하는 함수
    void GenerateNewOffsets()
    {
        // 메인 줄기 오차 계산
        for (int i = 1; i < segments - 1; i++)
        {
            coreOffsets[i] = Random.insideUnitSphere * coreJitter;
        }

        // 잔가지 오차 계산
        for (int b = 0; b < branchLines.Count; b++)
        {
            for (int i = 1; i < segments - 1; i++)
            {
                branchOffsets[b][i] = Random.insideUnitSphere * branchSpread;
            }
        }
    }

    // 계산된 데이터를 바탕으로 실시간 선을 그리는 함수
    void DrawLightningBeam()
    {
        Vector3 startPoint = transform.position;
        Vector3 endPoint = target.position;
        Vector3 direction = (endPoint - startPoint) / (segments - 1);

        // 1. 메인 줄기 좌표 적용
        corePositions[0] = startPoint;
        corePositions[segments - 1] = endPoint;
        for (int i = 1; i < segments - 1; i++)
        {
            Vector3 basePosition = startPoint + (direction * i);
            corePositions[i] = basePosition + coreOffsets[i];
        }
        coreLine.SetPositions(corePositions);

        // 2. 잔가지 좌표 적용
        for (int b = 0; b < branchLines.Count; b++)
        {
            LineRenderer branchLr = branchLines[b];
            branchLr.SetPosition(0, startPoint);
            branchLr.SetPosition(segments - 1, endPoint);

            for (int i = 1; i < segments - 1; i++)
            {
                branchLr.SetPosition(i, corePositions[i] + branchOffsets[b][i]);
            }
        }
    }
}