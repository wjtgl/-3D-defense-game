
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

public class TowerRotator : MonoBehaviour
{
    [Header("회전 설정")]
    public float rotationAngle = 90f;
    public float rotationSpeed = 5f;

    [Header("UI 버튼 설정")]
    public Button leftRotateButton;
    public Button rightRotateButton;

    [Header("디버그 설정")]
    public bool showDebugLog = true;
    public bool showCallStack = true;

    private float targetAngle;
    private bool isRotating = false;

    // 초기 회전값
    private float fixedX;
    private float fixedZ;

    // 초기 위치 기록 (기존 배치 유지)
    private Vector3 initialLocalPosition;

    private void Awake()
    {
        Vector3 currentRotation = transform.localEulerAngles;

        targetAngle = currentRotation.y;
        fixedX = currentRotation.x;
        fixedZ = currentRotation.z;

        initialLocalPosition = transform.localPosition;

        if (showDebugLog)
        {
            Debug.Log(
                $"[TowerRotator] 초기화\n" +
                $"Scene: {gameObject.scene.name}\n" +
                $"Object: {gameObject.name}\n" +
                $"Position: {initialLocalPosition}\n" +
                $"Rotation: {currentRotation}",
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

        // Q / E 키 회전
        if (Input.GetKeyDown(KeyCode.Q))
        {
            RotateLeft();
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            RotateRight();
        }

        if (isRotating)
        {
            UpdateRotation();
        }
    }

    private void ClearUISelection()
    {
        if (TowerPlaceUI.Instance == null)
            return;

        if (TowerPlaceUI.Instance.IsUIOpen)
            return;

        if (EventSystem.current == null)
            return;

        if (EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void UpdateRotation()
    {
        Quaternion targetRotation = Quaternion.Euler(
            fixedX,
            targetAngle,
            fixedZ
        );

        // 기존 위치는 변경하지 않고 회전만 처리
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            Mathf.Max(0f, rotationSpeed) * 90f * Time.deltaTime
        );

        if (Quaternion.Angle(
            transform.localRotation,
            targetRotation) <= 0.1f)
        {
            transform.localRotation = targetRotation;
            isRotating = false;

            if (showDebugLog)
            {
                Debug.Log(
                    $"[TowerRotator] 회전 완료\n" +
                    $"Scene: {gameObject.scene.name}\n" +
                    $"Object: {gameObject.name}\n" +
                    $"Target Y: {targetAngle}\n" +
                    $"Position: {transform.localPosition}",
                    this
                );
            }
        }
    }

    public void RotateLeft()
    {
        if (!isActiveAndEnabled || isRotating)
            return;

        LogRotationRequest("왼쪽", KeyCode.Q);

        targetAngle -= rotationAngle;
        isRotating = true;
    }

    public void RotateRight()
    {
        if (!isActiveAndEnabled || isRotating)
            return;

        LogRotationRequest("오른쪽", KeyCode.E);

        targetAngle += rotationAngle;
        isRotating = true;
    }

    private void LogRotationRequest(
        string direction,
        KeyCode key)
    {
        if (!showDebugLog)
            return;

        string callStack = "";

        if (showCallStack)
        {
            callStack =
                "\n호출 경로:\n" +
                Environment.StackTrace;
        }

        Debug.Log(
            $"[TowerRotator] {direction} 회전 요청\n" +
            $"Scene: {gameObject.scene.name}\n" +
            $"Object: {gameObject.name}\n" +
            $"Frame: {Time.frameCount}\n" +
            $"Key: {key}\n" +
            $"Key Pressed: {Input.GetKey(key)}\n" +
            $"Current Position: {transform.localPosition}\n" +
            $"Current Rotation: {transform.localEulerAngles}" +
            callStack,
            this
        );
    }

    // 타워를 중앙 타워 자식으로 등록
    public void RegisterTower(Transform tower)
    {
        if (tower == null)
            return;

        // 기존 월드 위치와 회전 유지
        tower.SetParent(transform, true);

        if (showDebugLog)
        {
            Debug.Log(
                $"[TowerRotator] 타워 등록 완료\n" +
                $"Tower: {tower.name}\n" +
                $"Parent: {gameObject.name}",
                this
            );
        }
    }

    // 타워를 중앙 타워에서 해제
    public void UnregisterTower(Transform tower)
    {
        if (tower == null)
            return;

        tower.SetParent(null, true);

        if (showDebugLog)
        {
            Debug.Log(
                $"[TowerRotator] 타워 등록 해제\n" +
                $"Tower: {tower.name}",
                this
            );
        }
    }
}
