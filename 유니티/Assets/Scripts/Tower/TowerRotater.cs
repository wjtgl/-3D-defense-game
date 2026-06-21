using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TowerRotator : MonoBehaviour
{
    [Header("회전 설정")]
    public float rotationAngle = 90f;  // 한 번에 회전할 각도 (90도 고정)
    public float rotationSpeed = 5f;   // 회전 속도 (클수록 빠름)

    [Header("UI 버튼 연결")]
    public Button leftRotateButton;    // Left Rotate 버튼 드래그&드롭
    public Button rightRotateButton;   // Right Rotate 버튼 드래그&드롭

    private float targetAngle;   // 목표 Y축 로컬 회전 각도
    private bool isRotating;     // 현재 회전 중 여부

    // 오브젝트 원래 X, Z 로컬 회전값 고정용
    private float fixedX;
    private float fixedZ;

    void Start()
    {
        // 로컬 기준으로 초기 각도 저장
        // → 부모 오브젝트의 Scale/Rotation 영향을 받지 않음
        targetAngle = transform.localEulerAngles.y;
        fixedX = transform.localEulerAngles.x;
        fixedZ = transform.localEulerAngles.z;

        if (leftRotateButton != null)
            leftRotateButton.onClick.AddListener(RotateLeft);
        if (rightRotateButton != null)
            rightRotateButton.onClick.AddListener(RotateRight);
    }

    void Update()
    {
        // TowerPlaceUI가 닫혀 있을 때만 EventSystem 포커스 해제
        // → UI 팝업 열린 상태에서 Buy 버튼 클릭이 막히는 문제 방지
        if (TowerPlaceUI.Instance != null && !TowerPlaceUI.Instance.IsUIOpen)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // Q/E 키로 회전 입력
        if (Input.GetKeyDown(KeyCode.Q))
            RotateLeft();
        if (Input.GetKeyDown(KeyCode.E))
            RotateRight();

        // 부드러운 회전 처리
        if (isRotating)
        {
            // 로컬 기준 목표 Quaternion 계산
            // → 부모의 Scale이 개입해도 위치가 틀어지지 않음
            Quaternion target = Quaternion.Euler(fixedX, targetAngle, fixedZ);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, target, Time.deltaTime * rotationSpeed);

            // 목표 각도에 충분히 가까워지면 딱 고정 후 종료
            if (Quaternion.Angle(transform.localRotation, target) < 0.5f)
            {
                transform.localRotation = target;
                isRotating = false;
            }
        }
    }

    // 왼쪽 90도 회전
    public void RotateLeft()
    {
        if (isRotating) return;
        targetAngle -= rotationAngle;
        isRotating = true;
    }

    // 오른쪽 90도 회전
    public void RotateRight()
    {
        if (isRotating) return;
        targetAngle += rotationAngle;
        isRotating = true;
    }

    // 타워 설치 시 호출 → CenterTower 자식으로 등록해 함께 회전
    public void RegisterTower(Transform tower)
    {
        tower.SetParent(this.transform);
        Debug.Log($"{tower.name} 등록 완료 → Center Tower와 함께 회전");
    }

    // 타워 제거 시 호출 → CenterTower 자식에서 해제
    public void UnregisterTower(Transform tower)
    {
        tower.SetParent(null);
        Debug.Log($"{tower.name} 해제 완료");
    }
}