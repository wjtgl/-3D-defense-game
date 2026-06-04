using UnityEngine;
using UnityEngine.EventSystems;

public class CameraController : MonoBehaviour
{

    [Header("중심점 (회전축) 설정")]
    [Tooltip("특정 건물을 축으로 잡으려면 드래그해서 넣으세요. 비워두면 현재 카메라가 바라보는 정면 지점을 축으로 잡습니다.")]
    public Transform target;
    public Vector3 defaultTargetPos = Vector3.zero;

    [Header("회전 속도 및 각도 제한")]
    public float rotateSpeed = 3.0f;     // 마우스 드래그 회전 민감도
    public float minPitch = 10f;         // 최대로 바닥을 볼 수 있는 각도 제한
    public float maxPitch = 80f;         // 최대로 위에서 내려다볼 수 있는 각도 제한

    private float yaw = 0f;              // 좌우 회전 각도
    private float pitch = 0f;            // 상하 회전 각도
    private float distance = 25f;        // 에디터에서 배치한 현재 카메라 거리를 보존하는 변수
    private Vector3 calculatedTargetPos; // 회전 중심점 좌표

    void Start()
    {
        // 인스펙터에 Target이 비어있다면, 현재 카메라가 '실제로 바라보고 있는 정면 지점'을 자동으로 추적합니다.
        if (target != null)
        {
            calculatedTargetPos = target.position;
        }
        else
        {
            Ray ray = new Ray(transform.position, transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 500f))
            {
                calculatedTargetPos = hit.point;
            }
            else
            {
                if (ray.direction.y != 0)
                {
                    float t = -ray.origin.y / ray.direction.y;
                    calculatedTargetPos = t > 0 ? ray.GetPoint(t) : defaultTargetPos;
                }
                else
                {
                    calculatedTargetPos = defaultTargetPos;
                }
            }
        }

        // 현재 에디터상의 카메라 위치와 계산된 중심점 사이의 거리를 측정하여 고정합니다.
        Vector3 dir = transform.position - calculatedTargetPos;
        distance = dir.magnitude;

        // 에디터 창에 배치해두신 카메라 본연의 X, Y 회전 각도를 소수점까지 그대로 흡수합니다.
        pitch = transform.eulerAngles.x;
        yaw = transform.eulerAngles.y;

        // 시작 타이밍에 첫 프레임 위치를 고정해 줍니다.
        UpdateCameraPosition(calculatedTargetPos);
    }

    void LateUpdate()
    {
        // 실시간 회전 중심축 좌표 확정
        Vector3 targetPos = target != null ? target.position : calculatedTargetPos;

        // 오직 마우스 좌클릭 드래그 회전만 가동합니다. (HandleZoom 삭제됨)
        HandleOrbit();

        UpdateCameraPosition(targetPos);
    }

    /// <summary>
    /// 마우스 좌클릭 드래그로 위아래/좌우 회전하는 기능
    /// </summary>
    void HandleOrbit()
    {
        if (Input.GetMouseButtonDown(0))
        {
            // UI를 누를 때는 카메라 회전 차단
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
        }

        if (Input.GetMouseButton(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // 마우스 이동량에 따라 상하좌우 각도를 누적시킵니다.
            yaw += Input.GetAxis("Mouse X") * rotateSpeed;
            pitch -= Input.GetAxis("Mouse Y") * rotateSpeed;

            // 위아래 고개가 한계를 벗어나 뒤집히지 않도록 잠금장치 가동
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    void UpdateCameraPosition(Vector3 targetPos)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 negateDistance = new Vector3(0.0f, 0.0f, -distance);
        Vector3 finalPosition = rotation * negateDistance + targetPos;

        transform.rotation = rotation;
        transform.position = finalPosition;
    }
}
