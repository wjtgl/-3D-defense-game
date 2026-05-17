using UnityEngine;

public class ObjectRotationController : MonoBehaviour
{
    [Header("회전 설정")]
    public Transform rotationPart;    // 회전할 부위 (상체 모델들)
    public float rotationSpeed = 10f; // 회전 속도 (높을수록 빠름)

    private float initialXRotation;
    private float initialZRotation;
    private float targetYRotation;

    void Start()
    {
        // 시작할 때의 각도를 저장하여 축 고정 (기울어짐 방지)
        if (rotationPart == null) rotationPart = transform;

        initialXRotation = rotationPart.localEulerAngles.x;
        initialZRotation = rotationPart.localEulerAngles.z;
        targetYRotation = rotationPart.localEulerAngles.y;
    }

    void Update()
    {
        HandleRotationInput();
    }

    void HandleRotationInput()
    {
        // 1. Q, E 키를 누를 때마다 목표 각도를 90도씩 변경
        if (Input.GetKeyDown(KeyCode.Q))
        {
            targetYRotation -= 90f;
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            targetYRotation += 90f;
        }

        // 2. Y축만 목표 각도로 부드럽게 회전 (X, Z는 고정)
        Quaternion targetRot = Quaternion.Euler(initialXRotation, targetYRotation, initialZRotation);
        rotationPart.localRotation = Quaternion.Slerp(rotationPart.localRotation, targetRot, Time.deltaTime * rotationSpeed);
    }
}