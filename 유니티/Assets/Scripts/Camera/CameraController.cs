using UnityEngine;
using UnityEngine.EventSystems;

public class CameraController : MonoBehaviour
{

    [Header("이동 속도 설정 (이 숫자를 키우면 더 빨라집니다)")]
    public float dragSpeed = 2.0f;       // 기본 드래그 속도 고속 버전

    [Header("줌(Zoom) 설정")]
    public float zoomSpeed = 15f;       // 줌 속도 시원하게 상향 버전
    public float minHeight = 5f;
    public float maxHeight = 40f;

    private Vector3 dragOrigin;
    private Camera cam;
    private bool isDragging = false;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        HandlePan();
        HandleZoom();
    }

    void HandlePan()
    {
        // 1. 좌클릭을 누른 최초 순간
        if (Input.GetMouseButtonDown(0))
        {
            // UI를 클릭했을 때는 화면이 드래그되지 않도록 방어
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            dragOrigin = Input.mousePosition;
            isDragging = true;
            return;
        }

        // 2. 좌클릭을 떼면 드래그 해제
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        // 3. 드래그 유지 상태일 때 실시간 이동
        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 currentMousePos = Input.mousePosition;
            Vector3 difference = dragOrigin - currentMousePos;

            // ★ [고속 보정]: 카메라 높이에 따른 속도 배율 최적화
            float heightMultiplier = transform.position.y / 10f;

            // ★ [반응성 극대화]: 자석처럼 빠르게 마우스를 따라오게 설정
            float currentSpeed = dragSpeed * heightMultiplier * 0.1f;

            // 쿼터뷰 사선 방향 평면 보정
            Vector3 forward = transform.forward;
            forward.y = 0;
            forward.Normalize();

            Vector3 right = transform.right;
            right.y = 0;
            right.Normalize();

            // 최종 이동 벡터 계산
            Vector3 moveDir = (right * difference.x + forward * difference.y) * currentSpeed;
            transform.position += moveDir;

            // 기준점 갱신
            dragOrigin = currentMousePos;
        }
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            Vector3 zoomDir = transform.forward * scroll * zoomSpeed;
            Vector3 nextPosition = transform.position + zoomDir;

            if (nextPosition.y >= minHeight && nextPosition.y <= maxHeight)
            {
                transform.position = nextPosition;
            }
        }
    }
}
