using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector]
    public GameObject currentTurret;

    [Header("타일 이펙트")]
    public GameObject tileEffectPrefab;

    [Header("타워 회전 시 이펙트 따라가기")]
    [Tooltip("설치된 타워가 회전하면 타일 이펙트도 따라가게 합니다.")]
    public bool followPlacedTower = true;

    [Tooltip("파티클이 기존 월드 위치에 남지 않도록 Local 시뮬레이션을 사용합니다.")]
    public bool useLocalParticleSimulation = true;

    private GameObject spawnedEffect;
    private MeshRenderer meshRenderer;

    // 이펙트는 Node의 자식으로 유지하되 월드 좌표를 회전축에 맞추어 갱신한다.
    // 타워가 파괴되더라도 이펙트가 같이 파괴되지 않는 구조.
    private Transform followedTower;
    private Transform followRoot;
    private Vector3 localPositionToRoot;
    private Quaternion localRotationToRoot;
    private Vector3 originalEffectLocalPosition;
    private Quaternion originalEffectLocalRotation;
    private bool hasOriginalEffectPose;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    private void OnEnable()
    {
        if (meshRenderer != null)
            meshRenderer.enabled = false;

        ShowTileEffect();
    }

    private void OnDisable()
    {
        if (spawnedEffect != null)
            spawnedEffect.SetActive(false);
    }

    private void LateUpdate()
    {
        if (spawnedEffect == null)
            return;

        if (!followPlacedTower || currentTurret == null)
        {
            if (followRoot != null)
                ResetEffectToNode();
            return;
        }

        Transform turret = currentTurret.transform;

        // 중앙 회전대(TowerRotator)를 기준으로 따라가면
        // 타워 자체의 조준 회전에는 이펙트가 휘둘리지 않는다.
        TowerRotator rotator = turret.GetComponentInParent<TowerRotator>();
        Transform desiredRoot = rotator != null ? rotator.transform : turret;

        if (desiredRoot != followRoot || turret != followedTower)
        {
            // 다른 타워로 바뀌었을 때는 새 타워가 기존 이펙트 위치를 기준으로 삼게 한다.
            if (followedTower != null && turret != followedTower)
                ResetEffectToNode();

            followedTower = turret;
            followRoot = desiredRoot;

            // 회전 시작 전의 이펙트 월드 위치/회전을 회전축 기준으로 기록.
            localPositionToRoot = followRoot.InverseTransformPoint(spawnedEffect.transform.position);
            localRotationToRoot = Quaternion.Inverse(followRoot.rotation) * spawnedEffect.transform.rotation;
        }

        // TowerRotator의 Update 회전이 끝난 다음 LateUpdate에서 동기화한다.
        spawnedEffect.transform.SetPositionAndRotation(
            followRoot.TransformPoint(localPositionToRoot),
            followRoot.rotation * localRotationToRoot
        );
    }

    private void ResetEffectToNode()
    {
        followedTower = null;
        followRoot = null;

        if (spawnedEffect == null || !hasOriginalEffectPose)
            return;

        spawnedEffect.transform.localPosition = originalEffectLocalPosition;
        spawnedEffect.transform.localRotation = originalEffectLocalRotation;
    }

    public void ShowTileEffect()
    {
        if (tileEffectPrefab == null)
            return;

        if (spawnedEffect == null)
        {
            // 기존 구조 유지: Node의 자식으로 이펙트 생성.
            spawnedEffect = Instantiate(
                tileEffectPrefab,
                transform.position,
                Quaternion.identity,
                transform
            );

            originalEffectLocalPosition = spawnedEffect.transform.localPosition;
            originalEffectLocalRotation = spawnedEffect.transform.localRotation;
            hasOriginalEffectPose = true;
            followedTower = null;
            followRoot = null;
        }
        else
        {
            spawnedEffect.SetActive(true);
        }

        ParticleSystem[] particles = spawnedEffect.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in particles)
        {
            if (ps == null)
                continue;

            if (useLocalParticleSimulation)
            {
                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }

            ps.Clear();
            ps.Play();
        }
    }

    public Vector3 GetSpawnPosition()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            return col.bounds.center;

        return transform.position;
    }

    private void OnMouseDown()
    {
        // 기존 클릭 방식 유지 (UI 위 여부는 기존 로직과 동일하게 통과).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // Backdrop UI가 3D 타일 클릭을 막지 않도록 여기서 return하지 않는다.
        }

        if (currentTurret != null)
            return;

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
