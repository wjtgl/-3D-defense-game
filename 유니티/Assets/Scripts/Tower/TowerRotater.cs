using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

public class TowerRotator : MonoBehaviour
{
    [Header("회전 설정")]
    public float rotationAngle = 90f;
    public float rotationSpeed = 5f;

    [Header("회전 쿨타임")]
    [Min(0f)] public float rotationCooldown = 10f;

    [Header("UI 버튼 설정")]
    public Button leftRotateButton;
    public Button rightRotateButton;

    [Header("스테이지 2 회전축 보정")]
    [Tooltip("스테이지 2에서만 CenterTower 아래 TowerTiles를 회전 중심으로 유지합니다.")]
    public bool correctStage2Pivot = true;

    [Tooltip("스테이지 2의 실제 타일 중심. 비어 있으면 CenterTower/TowerTiles 자동 검색.")]
    public Transform stage2RotationPivot;

    [Header("디버그 설정")]
    public bool showDebugLog = true;
    public bool showCallStack = true;

    private float targetAngle;
    private bool isRotating;
    private float nextRotationTime;
    private float fixedX;
    private float fixedZ;
    private Vector3 initialLocalPosition;
    private bool stage2PivotActive;

    public float RemainingCooldown => Mathf.Max(0f, nextRotationTime - Time.time);

    public bool CanRotate =>
        isActiveAndEnabled && !isRotating && RemainingCooldown <= 0f;

    private void Awake()
    {
        Vector3 currentRotation = transform.localEulerAngles;
        targetAngle = currentRotation.y;
        fixedX = currentRotation.x;
        fixedZ = currentRotation.z;
        initialLocalPosition = transform.localPosition;

        // 스테이지 1/3은 기존 방식(루트 회전)을 그대로 사용.
        string sceneName = gameObject.scene.name;
        bool isStage2 = sceneName.Contains("Stage 2") || sceneName.Contains("Stage2");
        if (correctStage2Pivot && isStage2)
        {
            if (stage2RotationPivot == null)
                stage2RotationPivot = transform.Find("TowerTiles");

            stage2PivotActive = stage2RotationPivot != null &&
                stage2RotationPivot != transform &&
                stage2RotationPivot.IsChildOf(transform);

            if (!stage2PivotActive)
                Debug.LogWarning(
                    "[TowerRotator] Stage 2 회전 중심 TowerTiles를 찾지 못했습니다. " +
                    "Inspector에서 Stage2 Rotation Pivot을 지정하세요.", this);
        }

        if (showDebugLog)
        {
            Debug.Log(
                $"[TowerRotator] 초기화\n" +
                $"Scene: {sceneName}\n" +
                $"Object: {gameObject.name}\n" +
                $"Position: {initialLocalPosition}\n" +
                $"Rotation: {currentRotation}\n" +
                $"Rotation Cooldown: {rotationCooldown}초\n" +
                $"Stage 2 중심 보정: {stage2PivotActive}\n" +
                $"Pivot: {(stage2RotationPivot != null ? stage2RotationPivot.name : "없음")}",
                this
            );
        }
    }

    private void OnEnable()
    {
        if (leftRotateButton != null)
        {
            leftRotateButton.onClick.RemoveListener(RotateLeft);
            leftRotateButton.onClick.AddListener(RotateLeft);
        }

        if (rightRotateButton != null)
        {
            rightRotateButton.onClick.RemoveListener(RotateRight);
            rightRotateButton.onClick.AddListener(RotateRight);
        }

        UpdateButtonState();
    }

    private void OnDisable()
    {
        if (leftRotateButton != null)
            leftRotateButton.onClick.RemoveListener(RotateLeft);
        if (rightRotateButton != null)
            rightRotateButton.onClick.RemoveListener(RotateRight);
    }

    private void Update()
    {
        ClearUISelection();

        if (Input.GetKeyDown(KeyCode.Q))
            RotateLeft();

        if (Input.GetKeyDown(KeyCode.E))
            RotateRight();

        if (isRotating)
            UpdateRotation();

        UpdateButtonState();
    }

    private void ClearUISelection()
    {
        if (TowerPlaceUI.Instance == null || TowerPlaceUI.Instance.IsUIOpen)
            return;
        if (EventSystem.current == null)
            return;
        if (EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void UpdateRotation()
    {
        Quaternion targetRotation = Quaternion.Euler(fixedX, targetAngle, fixedZ);
        Quaternion nextRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            Mathf.Max(0f, rotationSpeed) * 90f * Time.deltaTime
        );

        // Stage 2만: TowerTiles의 월드 중심을 회전 전/후 동일하게 보존.
        // CenterTower의 회전축이 타일과 어긋나 있는 Scene 설정을 보정합니다.
        // Node/이펙트/설치된 타워는 모두 루트의 자식 구조로 따라갑니다.
        ApplyRotationKeepingStage2Pivot(nextRotation);

        if (Quaternion.Angle(transform.localRotation, targetRotation) <= 0.1f)
        {
            ApplyRotationKeepingStage2Pivot(targetRotation);
            isRotating = false;

            if (showDebugLog)
            {
                Debug.Log(
                    $"[TowerRotator] 회전 완료\n" +
                    $"Scene: {gameObject.scene.name}\n" +
                    $"Object: {gameObject.name}\n" +
                    $"Target Y: {targetAngle}\n" +
                    $"Position: {transform.localPosition}\n" +
                    $"남은 쿨타임: {RemainingCooldown:F1}초",
                    this
                );
            }
        }
    }

    private void ApplyRotationKeepingStage2Pivot(Quaternion nextLocalRotation)
    {
        if (!stage2PivotActive || stage2RotationPivot == null)
        {
            transform.localRotation = nextLocalRotation;
            return;
        }

        Vector3 pivotWorldBefore = stage2RotationPivot.position;
        transform.localRotation = nextLocalRotation;
        Vector3 pivotWorldAfter = stage2RotationPivot.position;

        // 회전 때문에 중심이 움직인 만큼 루트를 반대로 이동시킵니다.
        // 별도 앵커 오브젝트가 필요 없고, 다른 스테이지에는 영향을 주지 않습니다.
        transform.position += pivotWorldBefore - pivotWorldAfter;
    }

    public void RotateLeft()
    {
        if (!TryStartRotation()) return;
        LogRotationRequest("왼쪽", KeyCode.Q);
        targetAngle -= rotationAngle;
        isRotating = true;
        StartRotationCooldown();
    }

    public void RotateRight()
    {
        if (!TryStartRotation()) return;
        LogRotationRequest("오른쪽", KeyCode.E);
        targetAngle += rotationAngle;
        isRotating = true;
        StartRotationCooldown();
    }

    private bool TryStartRotation()
    {
        if (!isActiveAndEnabled || isRotating)
            return false;

        if (RemainingCooldown > 0f)
        {
            if (showDebugLog)
                Debug.Log(
                    $"[TowerRotator] 회전 쿨타임 중!\n" +
                    $"남은 시간: {RemainingCooldown:F1}초", this);
            return false;
        }

        return true;
    }

    private void StartRotationCooldown()
    {
        nextRotationTime = Time.time + rotationCooldown;
        if (showDebugLog)
            Debug.Log(
                $"[TowerRotator] 회전 쿨타임 시작\n" +
                $"쿨타임: {rotationCooldown:F1}초", this);
        UpdateButtonState();
    }

    private void UpdateButtonState()
    {
        bool interactable = CanRotate;
        if (leftRotateButton != null)
            leftRotateButton.interactable = interactable;
        if (rightRotateButton != null)
            rightRotateButton.interactable = interactable;
    }

    private void LogRotationRequest(string direction, KeyCode key)
    {
        if (!showDebugLog) return;
        string callStack = showCallStack
            ? "\n호출 경로:\n" + Environment.StackTrace : "";
        Debug.Log(
            $"[TowerRotator] {direction} 회전 요청\n" +
            $"Scene: {gameObject.scene.name}\n" +
            $"Object: {gameObject.name}\n" +
            $"Frame: {Time.frameCount}\n" +
            $"Key: {key}\n" +
            $"Key Pressed: {Input.GetKey(key)}\n" +
            $"Current Position: {transform.localPosition}\n" +
            $"Current Rotation: {transform.localEulerAngles}\n" +
            $"Cooldown: {rotationCooldown}초" + callStack,
            this
        );
    }

    public void RegisterTower(Transform tower)
    {
        if (tower == null) return;
        tower.SetParent(transform, true);
        if (showDebugLog)
            Debug.Log(
                $"[TowerRotator] 타워 등록 완료\n" +
                $"Tower: {tower.name}\nParent: {gameObject.name}", this);
    }

    public void UnregisterTower(Transform tower)
    {
        if (tower == null) return;
        tower.SetParent(null, true);
        if (showDebugLog)
            Debug.Log(
                $"[TowerRotator] 타워 등록 해제\nTower: {tower.name}", this);
    }
}
