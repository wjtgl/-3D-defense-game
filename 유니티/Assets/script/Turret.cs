using UnityEngine;


public class Turret : MonoBehaviour
{
    [Header("회전 설정")]
    public Transform partToRotate;    // 회전할 타워 상체
    public float rotationSpeed = 10f; // 회전 부드러움
    private Quaternion targetRotation;
    private bool isRotating = false;  // 현재 회전 중인지 여부
    private bool isSelected = false;  // 클릭 선택 여부

    [Header("사격 및 이펙트")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public GameObject muzzleFlashPrefab;
    public float range = 15f;
    public float fireRate = 1f;
    private float fireCountdown = 0f;

    void Start()
    {
        if (partToRotate == null) partToRotate = transform;
        targetRotation = partToRotate.rotation;
    }

    void OnMouseDown()
    {
        // 최신 방식: 모든 타워 선택 해제 후 이 타워만 선택
        Turret[] allTurrets = Object.FindObjectsByType<Turret>(FindObjectsSortMode.None);
        foreach (Turret t in allTurrets) t.isSelected = false;

        isSelected = true;
        Debug.Log(gameObject.name + " 선택됨! Q/E로 회전 가능.");
    }

    void Update()
    {
        HandleInput();
        ApplyRotation();

        // [핵심] 회전 중이 아닐 때만 공격 감지 및 사격 로직 실행
        if (!isRotating)
        {
            if (IsEnemyInSight())
            {
                if (fireCountdown <= 0f)
                {
                    Shoot();
                    fireCountdown = 1f / fireRate;
                }
            }
        }

        if (fireCountdown > 0) fireCountdown -= Time.deltaTime;
    }

    void HandleInput()
    {
        if (!isSelected) return;

        // Q: 왼쪽 90도, E: 오른쪽 90도
        if (Input.GetKeyDown(KeyCode.Q)) Rotate90(90f); // 유니티 좌표계 기준 왼쪽
        if (Input.GetKeyDown(KeyCode.E)) Rotate90(-90f); // 유니티 좌표계 기준 오른쪽
    }

    void Rotate90(float angle)
    {
        targetRotation *= Quaternion.Euler(0, angle, 0);
        isRotating = true;
    }

    void ApplyRotation()
    {
        // 부드러운 회전 처리
        partToRotate.rotation = Quaternion.Slerp(partToRotate.rotation, targetRotation, Time.deltaTime * rotationSpeed);

        // 회전이 거의 완료되었는지 확인 (오차 0.1도 이내)
        if (Quaternion.Angle(partToRotate.rotation, targetRotation) < 0.1f)
        {
            partToRotate.rotation = targetRotation;
            isRotating = false;
        }
    }

    bool IsEnemyInSight()
    {
        if (firePoint == null) return false;

        RaycastHit hit;
        // firePoint의 정면(Z축)으로 range만큼 레이저를 발사
        if (Physics.Raycast(firePoint.position, firePoint.forward, out hit, range))
        {
            if (hit.collider.CompareTag("Enemy"))
            {
                return true;
            }
        }
        return false;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        // 총알 소환 (현재 firePoint의 방향 그대로 직진)
        Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

        // 발사 이펙트
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, firePoint.position, firePoint.rotation);
            Destroy(flash, 0.5f);
        }
    }

    // 개발자용: 씬 뷰에서 공격 사거리 표시 (회전 중에는 노란색, 사격 가능 시 빨간색)
    void OnDrawGizmos()
    {
        if (firePoint == null) return;
        Gizmos.color = isRotating ? Color.yellow : Color.red;
        Gizmos.DrawRay(firePoint.position, firePoint.forward * range);
    }
}