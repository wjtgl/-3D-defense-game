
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
    [Min(0f)]
    public float rotationCooldown = 10f;

    [Header("UI 버튼 설정")]
    public Button leftRotateButton;
    public Button rightRotateButton;

    [Header("디버그 설정")]
    public bool showDebugLog = true;
    public bool showCallStack = true;

    private float targetAngle;
    private bool isRotating = false;

    // 다음 회전이 가능한 시간
    private float nextRotationTime = 0f;

    // 초기 회전값
    private float fixedX;
    private float fixedZ;

    // 초기 위치 기록
    private Vector3 initialLocalPosition;

    // 남은 쿨타임
    public float RemainingCooldown =>
        Mathf.Max(0f, nextRotationTime - Time.time);

    // 회전 가능 여부
    public bool CanRotate =>
        isActiveAndEnabled &&
        !isRotating &&
        RemainingCooldown <= 0f;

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
                $"Rotation: {currentRotation}\n" +
                $"Rotation Cooldown: {rotationCooldown}초",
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

        // Q 키: 왼쪽 회전
        if (Input.GetKeyDown(KeyCode.Q))
        {
            RotateLeft();
        }

        // E 키: 오른쪽 회전
        if (Input.GetKeyDown(KeyCode.E))
        {
            RotateRight();
        }

        // 회전 애니메이션
        if (isRotating)
        {
            UpdateRotation();
        }

        // 쿨타임에 따라 버튼 상태 갱신
        UpdateButtonState();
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

        // 위치는 변경하지 않고 회전만 처리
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
                    $"Position: {transform.localPosition}\n" +
                    $"남은 쿨타임: {RemainingCooldown:F1}초",
                    this
                );
            }
        }
    }

    public void RotateLeft()
    {
        if (!TryStartRotation())
            return;

        LogRotationRequest("왼쪽", KeyCode.Q);

        targetAngle -= rotationAngle;
        isRotating = true;

        StartRotationCooldown();
    }

    public void RotateRight()
    {
        if (!TryStartRotation())
            return;

        LogRotationRequest("오른쪽", KeyCode.E);

        targetAngle += rotationAngle;
        isRotating = true;

        StartRotationCooldown();
    }

    // 회전 요청 가능 여부 검사
    private bool TryStartRotation()
    {
        if (!isActiveAndEnabled)
            return false;

        // 현재 회전 중이면 추가 회전 방지
        if (isRotating)
            return false;

        // 쿨타임 중이면 추가 회전 방지
        if (RemainingCooldown > 0f)
        {
            if (showDebugLog)
            {
                Debug.Log(
                    $"[TowerRotator] 회전 쿨타임 중!\n" +
                    $"남은 시간: {RemainingCooldown:F1}초",
                    this
                );
            }

            return false;
        }

        return true;
    }

    // 회전 시작 시 쿨타임 적용
    private void StartRotationCooldown()
    {
        nextRotationTime = Time.time + rotationCooldown;

        if (showDebugLog)
        {
            Debug.Log(
                $"[TowerRotator] 회전 쿨타임 시작\n" +
                $"쿨타임: {rotationCooldown:F1}초",
                this
            );
        }

        UpdateButtonState();
    }

    // 쿨타임 및 회전 상태에 따라 UI 버튼 제어
    private void UpdateButtonState()
    {
        bool interactable = CanRotate;

        if (leftRotateButton != null)
        {
            leftRotateButton.interactable = interactable;
        }

        if (rightRotateButton != null)
        {
            rightRotateButton.interactable = interactable;
        }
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
            $"Current Rotation: {transform.localEulerAngles}\n" +
            $"Cooldown: {rotationCooldown}초" +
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
