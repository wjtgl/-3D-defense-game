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
    public bool correctStage2Pivot = true;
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
    private Vector3 stage2CenterLocal;
    // 루트 피벗이 모델 밖에 있어도 UI와 회전이 동일한 중심을 사용합니다.
    public Vector3 RotationCenterWorld => stage2PivotActive
        ? transform.TransformPoint(stage2CenterLocal) : transform.position;
    public float RemainingCooldown => Mathf.Max(0f, nextRotationTime - Time.time);
    public bool CanRotate => isActiveAndEnabled && !isRotating && RemainingCooldown <= 0f;

    private void Awake()
    {
        Vector3 rotation = transform.localEulerAngles;
        targetAngle = rotation.y;
        fixedX = rotation.x;
        fixedZ = rotation.z;
        initialLocalPosition = transform.localPosition;
        string sceneName = gameObject.scene.name;
        bool isStage2 = sceneName.Contains("Stage 2") || sceneName.Contains("Stage2");
        if (correctStage2Pivot && isStage2)
        {
            Vector3 center;
            stage2PivotActive = TryFindStage2Center(out center);
            if (stage2PivotActive) stage2CenterLocal = transform.InverseTransformPoint(center);
            else Debug.LogWarning("[TowerRotator] 기지 중심을 찾지 못했습니다. Stage2 Rotation Pivot에 기지 중앙 앵커를 지정하세요.", this);
        }
        if (showDebugLog)
            Debug.Log($"[TowerRotator] 초기화: {sceneName}, 위치={initialLocalPosition}, 중심 보정={stage2PivotActive}", this);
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
        if (leftRotateButton != null) leftRotateButton.onClick.RemoveListener(RotateLeft);
        if (rightRotateButton != null) rightRotateButton.onClick.RemoveListener(RotateRight);
    }
    private void Update()
    {
        ClearUISelection();
        if (Input.GetKeyDown(KeyCode.Q)) RotateLeft();
        if (Input.GetKeyDown(KeyCode.E)) RotateRight();
        if (isRotating) UpdateRotation();
        UpdateButtonState();
    }
    private void ClearUISelection()
    {
        if (TowerPlaceUI.Instance == null || TowerPlaceUI.Instance.IsUIOpen) return;
        if (EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
    private void UpdateRotation()
    {
        Quaternion target = Quaternion.Euler(fixedX, targetAngle, fixedZ);
        Quaternion next = Quaternion.RotateTowards(transform.localRotation, target,
            Mathf.Max(0f, rotationSpeed) * 90f * Time.deltaTime);
        ApplyRotationKeepingStage2Pivot(next);
        if (Quaternion.Angle(transform.localRotation, target) <= 0.1f)
        {
            ApplyRotationKeepingStage2Pivot(target);
            isRotating = false;
            Stage1TutorialController.NotifyRotationCompleted(this);
            if (showDebugLog)
                Debug.Log($"[TowerRotator] 회전 완료: Y={targetAngle}, 남은 쿨타임={RemainingCooldown:F1}", this);
        }
    }
    private void ApplyRotationKeepingStage2Pivot(Quaternion nextLocalRotation)
    {
        if (!stage2PivotActive)
        {
            transform.localRotation = nextLocalRotation;
            return;
        }
        Vector3 centerBefore = transform.TransformPoint(stage2CenterLocal);
        transform.localRotation = nextLocalRotation;
        transform.position += centerBefore - transform.TransformPoint(stage2CenterLocal);
    }
    private bool TryFindStage2Center(out Vector3 center)
    {
        // TowerTiles 컨테이너 원점은 실제 중앙이 아닐 수 있습니다.
        if (stage2RotationPivot != null && stage2RotationPivot.name != "TowerTiles")
        {
            center = stage2RotationPivot.position;
            return true;
        }
        // 전달된 Stage 2 계층의 실제 중앙 모델을 우선 사용합니다.
        Transform model = transform.Find("middletower_2_1");
        if (model == null)
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child.name == "middletower_2_1" && child.gameObject.activeInHierarchy)
                { model = child; break; }
        if (model != null)
        {
            bool found = false;
            Bounds bounds = default;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer is ParticleSystemRenderer) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (found)
            {
                center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                return true;
            }
        }
        Vector3 sum = Vector3.zero;
        int count = 0;
        foreach (Node node in GetComponentsInChildren<Node>(true))
            if (node != null) { sum += node.GetSpawnPosition(); count++; }
        center = count > 0 ? sum / count : transform.position;
        return count > 0;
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
        if (!Stage1TutorialController.CanRotate(this)) return false;
        if (!isActiveAndEnabled || isRotating) return false;
        if (RemainingCooldown > 0f)
        {
            if (showDebugLog) Debug.Log($"[TowerRotator] 쿨타임: {RemainingCooldown:F1}초", this);
            return false;
        }
        return true;
    }
    private void StartRotationCooldown()
    {
        nextRotationTime = Time.time + rotationCooldown;
        Stage1TutorialController.NotifyRotationStarted(this);
        if (showDebugLog) Debug.Log($"[TowerRotator] 쿨타임 시작: {rotationCooldown:F1}초", this);
        UpdateButtonState();
    }
    // 연습 회전의 쿨타임을 실제 전투로 넘기지 않습니다.
    public void ResetCooldownAfterTutorial()
    {
        nextRotationTime = Time.time;
        UpdateButtonState();
    }
    private void UpdateButtonState()
    {
        bool interactable = CanRotate;
        if (leftRotateButton != null) leftRotateButton.interactable = interactable;
        if (rightRotateButton != null) rightRotateButton.interactable = interactable;
    }
    private void LogRotationRequest(string direction, KeyCode key)
    {
        if (!showDebugLog) return;
        string trace = showCallStack ? "\n호출 경로:\n" + Environment.StackTrace : "";
        Debug.Log($"[TowerRotator] {direction} 회전: {gameObject.scene.name}, {name}, Key={key}, 위치={transform.localPosition}" + trace, this);
    }
    public void RegisterTower(Transform tower)
    {
        if (tower == null) return;
        tower.SetParent(transform, true);
        if (showDebugLog) Debug.Log($"[TowerRotator] 타워 등록: {tower.name}", this);
    }
    public void UnregisterTower(Transform tower)
    {
        if (tower == null) return;
        tower.SetParent(null, true);
        if (showDebugLog) Debug.Log($"[TowerRotator] 타워 해제: {tower.name}", this);
    }
}
