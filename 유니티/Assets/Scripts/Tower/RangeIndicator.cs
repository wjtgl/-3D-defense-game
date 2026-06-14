using UnityEngine;

// 정의: 360도 Raycast로 장애물을 감지해 동적으로 사거리 메시를 생성하는 스크립트
// RangeIndicator 오브젝트에 붙임
public class RangeIndicator : MonoBehaviour
{
    [Header("메시 설정")]
    public int rayCount = 120;
    public float meshHeight = 0.1f;

    [Header("레이어 설정")]
    public LayerMask obstacleMask;
    public LayerMask groundMask;

    [Header("색상")]
    public Color indicatorColor = new Color(0f, 0.5f, 1f, 0.35f);

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private float range;

    void Awake()
    {
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshRenderer = gameObject.AddComponent<MeshRenderer>();

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_Blend", 0);
        mat.SetFloat("_AlphaClip", 0);
        mat.renderQueue = 3000;
        mat.SetColor("_BaseColor", indicatorColor);
        mat.SetColor("_EmissionColor", new Color(0f, 0.3f, 0.8f, 1f));
        mat.EnableKeyword("_EMISSION");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        meshRenderer.material = mat;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    void OnEnable()
    {
        // 0.1초마다 갱신 (실시간처럼 보이면서 성능 유지)
        InvokeRepeating("DrawMesh", 0f, 0.1f);
    }

    void OnDisable()
    {
        CancelInvoke("DrawMesh");
    }

    // 외부에서 호출: 범위 설정
    public void SetRange(float range)
    {
        this.range = range;
    }

    void DrawMesh()
    {
        if (range <= 0f) return;

        Vector3 origin = transform.position;
        float angleStep = 360f / rayCount;

        Vector3[] vertices = new Vector3[rayCount + 1];
        int[] triangles = new int[rayCount * 3];

        // 중심점
        vertices[0] = Vector3.zero;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = i * angleStep;
            Vector3 dir = DirFromAngle(angle);

            // 장애물 감지
            if (Physics.Raycast(origin, dir, out RaycastHit hit, range, obstacleMask))
            {
                // 장애물에 막히면 그 위치까지만
                vertices[i + 1] = transform.InverseTransformPoint(
                    new Vector3(hit.point.x, origin.y + meshHeight, hit.point.z));
            }
            else
            {
                // 장애물 없으면 지면 Raycast로 높이 보정
                Vector3 endPoint = origin + dir * range;
                if (Physics.Raycast(new Vector3(endPoint.x, origin.y + 5f, endPoint.z),
                    Vector3.down, out RaycastHit groundHit, 10f, groundMask))
                {
                    vertices[i + 1] = transform.InverseTransformPoint(
                        new Vector3(groundHit.point.x, groundHit.point.y + meshHeight, groundHit.point.z));
                }
                else
                {
                    vertices[i + 1] = transform.InverseTransformPoint(
                        new Vector3(endPoint.x, origin.y + meshHeight, endPoint.z));
                }
            }
        }

        // 삼각형 인덱스 구성
        for (int i = 0; i < rayCount; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = (i + 1) % rayCount + 1;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        meshFilter.mesh = mesh;
    }

    Vector3 DirFromAngle(float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
    }
}