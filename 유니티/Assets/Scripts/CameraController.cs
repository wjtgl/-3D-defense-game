using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("줌 설정")]
    public float scrollSpeed = 50f;      // 줌 속도
    public float minZoom = 10f;          // 최소 줌 거리 (가까이)
    public float maxZoom = 100f;         // 최대 줌 거리 (멀리)

    [Header("이동 설정 (선택 사항)")]
    public float moveSpeed = 20f; //카메라 이동 속도

    private Camera cam;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cam = GetComponent<Camera>();
        if(cam==null)
        {
            cam = Camera.main;
        }
    }

    // Update is called once per frame
    void Update()
    {
        // 1.마우스 휠 입력 값 가져오기
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        // 2. 카메라의 시야각(FOV) 또는 위치 변경
        if (cam.orthographic)
        {
            // 2D/오르소그래픽 카메라일 경우
            cam.orthographicSize -= scroll * scrollSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
        else
        {
            // 3. 3D 원근(Perspective) 카메라일 경우 (Z축 앞뒤 이동)
            Vector3 zoom = transform.forward * scroll * scrollSpeed;
            transform.Translate(zoom, Space.World);

            // 거리 제한을 원할 경우 아래 주석을 해제할 수 있습니다.
            // Vector3 clampedPosition = transform.position;
            // 카메라 위치 제한 로직 추가 가능
        }
    }
}
