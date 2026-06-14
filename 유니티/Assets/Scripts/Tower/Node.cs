using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject currentTurret;

    [Header("타일 이펙트")]
    public GameObject tileEffectPrefab; // TowerTilesEffect 프리팹 연결

    private GameObject spawnedEffect;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    void OnEnable()
    {
        // 파란 네모 숨기기
        if (meshRenderer != null)
            meshRenderer.enabled = false;

        // 이펙트 생성
        if (tileEffectPrefab != null && spawnedEffect == null)
        {
            spawnedEffect = Instantiate(tileEffectPrefab, transform.position, Quaternion.identity, transform);
        }
        else if (spawnedEffect != null)
        {
            spawnedEffect.SetActive(true);
        }
    }

    void OnDisable()
    {
        if (spawnedEffect != null)
            spawnedEffect.SetActive(false);
    }

    public Vector3 GetSpawnPosition()
    {
        return transform.position;
    }

    void OnMouseDown()
    {
        if (EventSystem.current.IsPointerOverGameObject())
            return;

        if (currentTurret != null)
            return;

        TowerPlaceUI.Instance.OpenUI(this);
    }
}