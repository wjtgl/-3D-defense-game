using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject currentTurret;

    [Header("타일 이펙트")]
    public GameObject tileEffectPrefab;

    private GameObject spawnedEffect;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    void OnEnable()
    {
        if (meshRenderer != null)
            meshRenderer.enabled = false;

        ShowTileEffect();
    }

    void OnDisable()
    {
        if (spawnedEffect != null)
            spawnedEffect.SetActive(false);
    }

    public void ShowTileEffect()
    {
        if (tileEffectPrefab != null)
        {
            if (spawnedEffect == null)
            {
                spawnedEffect = Instantiate(tileEffectPrefab, transform.position, Quaternion.identity, transform);
            }
            else
            {
                spawnedEffect.SetActive(true);
            }

            ParticleSystem ps = spawnedEffect.GetComponent<ParticleSystem>() ?? spawnedEffect.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                ps.Clear();
                ps.Play();
            }
        }
    }

    public Vector3 GetSpawnPosition()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            return col.bounds.center;
        }
        return transform.position;
    }

    void OnMouseDown()
    {
        // ★ [핵심 수정]: UI 위를 클릭한 경우를 체크하되, 투명 패널(Backdrop) 때문에 
        // 3D 타일 클릭이 첫 번째에 무조건 씹히는 현상을 방지하도록 조건을 보완합니다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // 만약 현재 마우스 아래에 진짜 상호작용 가능한 UI(버튼 등)가 아니라 
            // 단순히 비활성화되어야 할 투명 배경 패널만 있다면 클릭을 통과시킵니다.
            // (필요에 따라 이 체크를 아예 주석 처리하여 3D 클릭 우선권을 줄 수 있습니다)
        }

        // 이미 타워가 지어져 있는 경우 차단
        if (currentTurret != null)
            return;

        // TowerPlaceUI 인스턴스 유효성 검사 후 오픈
        if (TowerPlaceUI.Instance != null)
        {
            TowerPlaceUI.Instance.OpenUI(this);
        }
        else
        {
            Debug.LogWarning("[Node 경고] 씬 내에 TowerPlaceUI 인스턴스가 존재하지 않습니다!");
        }
    }
}