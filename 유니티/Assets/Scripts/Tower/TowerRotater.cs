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

    private float targetAngle;   // 목표 Y축 회전 각도
    private bool isRotating;     // 현재 회전 중 여부

    // 오브젝트 원래 X, Z 회전값 고정용
    private float fixedX;
    private float fixedZ;

    void Start()
    {
        // 현재 Y 각도를 목표 각도로 초기화
        targetAngle = transform.eulerAngles.y;

        // X, Z 회전값을 시작 시점 기준으로 고정
        // → 회전 중 X, Z가 틀어지는 문제 방지
        fixedX = transform.eulerAngles.x;
        fixedZ = transform.eulerAngles.z;

        if (leftRotateButton != null)
            leftRotateButton.onClick.AddListener(RotateLeft);
        if (rightRotateButton != null)
            rightRotateButton.onClick.AddListener(RotateRight);
    }

    void Update()
    {
        // UI 팝업이 열려있지 않을 때만 포커스 해제
        // 팝업 열린 상태에서 Buy 버튼 클릭이 막히는 문제 방지
        if (TowerPlaceUI.Instance != null && !TowerPlaceUI.Instance.IsUIOpen)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        if (Input.GetKeyDown(KeyCode.Q))
            RotateLeft();
        if (Input.GetKeyDown(KeyCode.E))
            RotateRight();

        // 부드러운 회전 처리
        if (isRotating)
        {
            float currentY = transform.eulerAngles.y;
            float newY = Mathf.LerpAngle(currentY, targetAngle, Time.deltaTime * rotationSpeed);

            // Y축만 변경하고 X, Z는 고정값 유지
            transform.eulerAngles = new Vector3(fixedX, newY, fixedZ);

            // 목표 각도에 충분히 가까워지면 고정 후 종료
            if (Mathf.Abs(Mathf.DeltaAngle(newY, targetAngle)) < 0.5f)
            {
                transform.eulerAngles = new Vector3(fixedX, targetAngle, fixedZ);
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

    // 타워 설치 시 호출 → Center Tower 자식으로 등록
    public void RegisterTower(Transform tower)
    {
        tower.SetParent(this.transform);
        Debug.Log($"{tower.name} 등록 완료 → Center Tower와 함께 회전");
    }

    // 타워 제거 시 호출 → Center Tower 자식에서 해제
    public void UnregisterTower(Transform tower)
    {
        tower.SetParent(null);
        Debug.Log($"{tower.name} 해제 완료");
    }
}