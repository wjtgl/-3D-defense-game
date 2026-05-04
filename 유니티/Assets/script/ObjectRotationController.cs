using UnityEngine;

public class ObjectRotationController : MonoBehaviour
{
    [Header("회전 설정")]
    public Transform rotationPart;
    public float rotationSpeed = 10f;

    private float initialXRotation;
    private float initialZRotation;
    private float targetYRotation;
    private bool isSelected = false; // 기본적으로 회전 대기 상태

    void Start()
    {
        if (rotationPart == null) rotationPart = transform;
        // 초기 X, Z 회전값을 저장하여 기울어짐을 방지합니다.

        initialXRotation = rotationPart.localEulerAngles.x;
        initialZRotation = rotationPart.localEulerAngles.z;
        targetYRotation = rotationPart.localEulerAngles.y;
    }

    // 마우스 클릭 시 타워 직접 선택
    void OnMouseDown()
    {
        isSelected = true;
        Debug.Log(gameObject.name + " 타워가 선택되었습니다. Q/E로 회전하세요.");
    }

    void Update()
    {
        // 다른 곳(빈 공간이나 다른 오브젝트)을 클릭하면 선택 해제
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.transform != transform && hit.transform.parent != transform)
                {
                    isSelected = false;
                }
            }
            else // 빈 공간 클릭 시
            {
                isSelected = false;
            }
        }

        // 선택되지 않은 상태에서는 회전 로직 실행 중단
        if (!isSelected) return;

        // Q, E 키로 회전
        if (Input.GetKeyDown(KeyCode.Q))
        {
            targetYRotation -= 90f;
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            targetYRotation += 90f;
        }

        // X, Z축은 초기값으로 고정하고 Y축만 회전
        Quaternion targetRotation = Quaternion.Euler(initialXRotation, targetYRotation, initialZRotation);
        rotationPart.localRotation = Quaternion.Slerp(rotationPart.localRotation, targetRotation, Time.deltaTime * rotationSpeed);
    }
}
