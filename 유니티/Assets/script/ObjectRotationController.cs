using UnityEngine;

public class ObjectRotationController : MonoBehaviour
{
    [Header("회전 설정")]
    public Transform rotationPart; //실제 돌아갈 오브젝트
    public float rotationSpeed = 10f; //회전 속도

    private Quaternion targetRotation;
    private bool isRotating = false;
    private bool isSelcted = false;

    // 다른 스크립트(공격 등)에서 이 오브젝트가 회전 중인지 확인할 때 사용
    public bool IsRotationg => isRotating;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (rotationPart == null) rotationPart = transform;
        targetRotation = rotationPart.rotation;
    }

    void OnMouseDown()
    {
        // 클릭 시 선택 (인벤토리나 빌드 매니저가 있다면 거기서 관리해도 됨)
        isSelcted = true;
        Debug.Log(gameObject.name + " 제어 모드 활성화 (Q/E 회전)");
    }

    // Update is called once per frame
    void Update()
    {
        if (!isSelcted) return;
        if (Input.GetKeyDown(KeyCode.Q)) RotateByStep(-90f);
        if (Input.GetKeyDown(KeyCode.E)) RotateByStep(90f);

        ApplySmoothRotation();
    }

    void RotateByStep(float angle)
    {
        targetRotation *= Quaternion.Euler(0, angle, 0);
        isRotating = true;
    }

    void ApplySmoothRotation()
    {
        rotationPart.rotation = Quaternion.Slerp(rotationPart.rotation, targetRotation, Time.deltaTime * rotationSpeed);

        // 회전이 거의 완료되었는지 체크
        if (Quaternion.Angle(rotationPart.rotation, targetRotation) < 0.1f)
        {
            rotationPart.rotation = targetRotation;
            isRotating = false;
        }
    }
}
