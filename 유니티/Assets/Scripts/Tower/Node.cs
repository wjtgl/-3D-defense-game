using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector] public GameObject currentTurret;
    [Header("타일 이펙트")]
    public GameObject tileEffectPrefab;
    public bool useLocalParticleSimulation = true;
    [Header("설치된 타워 이펙트 유지")]
    public bool keepEffectAfterTowerPlaced = true;
    public bool showEffectDebugLog = false;
    [Header("타일 이펙트 위치")]
    [Tooltip("선택 사항. 지정하면 이 위치에 이펙트를 생성합니다. 비우면 Stage 2에서 실제 설치 중심을 사용합니다.")]
    public Transform tileEffectAnchor;
    public Vector3 tileEffectWorldOffset = Vector3.zero;

    private GameObject spawnedEffect;
    private MeshRenderer nodeMesh;
    private Vector3 initialEffectLocalPosition;
    private Quaternion initialEffectLocalRotation;
    private bool hasEffectInitialPose;
    private bool warnedMissingRotator;
    private TowerRotator cachedRotator;

    private void Awake() { nodeMesh = GetComponent<MeshRenderer>(); }
    private void OnEnable()
    {
        if (nodeMesh != null) nodeMesh.enabled = false;
        if (currentTurret != null && keepEffectAfterTowerPlaced) AttachEffectToTowerRotation();
        else ShowTileEffect();
    }
    private void OnDisable()
    {
        if (currentTurret != null && keepEffectAfterTowerPlaced) AttachEffectToTowerRotation();
        else if (spawnedEffect != null && spawnedEffect.transform.parent == transform)
            spawnedEffect.SetActive(false);
    }
    private void LateUpdate()
    {
        if (currentTurret != null && keepEffectAfterTowerPlaced) AttachEffectToTowerRotation();
        else if (currentTurret == null && spawnedEffect != null && spawnedEffect.transform.parent != transform)
            RestoreEffectToNode();
    }
    public void AttachEffectToTowerRotation(TowerRotator preferredRotator = null)
    {
        if (!keepEffectAfterTowerPlaced || currentTurret == null) return;
        EnsureEffectCreated();
        if (spawnedEffect == null) return;
        if (preferredRotator != null) cachedRotator = preferredRotator;
        TowerRotator rotator = cachedRotator;
        if (rotator == null) rotator = GetComponentInParent<TowerRotator>(true);
        if (rotator == null) rotator = currentTurret.GetComponentInParent<TowerRotator>(true);
        if (rotator != null) cachedRotator = rotator;
        Transform targetParent = rotator != null ? rotator.transform : currentTurret.transform;
        if (rotator == null && !warnedMissingRotator)
        {
            warnedMissingRotator = true;
            Debug.LogWarning($"[Node] {name}: TowerRotator가 없어 타워에 이펙트를 연결합니다.", this);
        }
        if (spawnedEffect.transform.parent != targetParent)
        {
            spawnedEffect.transform.SetParent(targetParent, true);
            ConfigureParticleSimulation();
            if (showEffectDebugLog) Debug.Log($"[Node] {name}: 이펙트 부모={targetParent.name}", this);
        }
        if (!spawnedEffect.activeSelf) spawnedEffect.SetActive(true);
    }
    public void RestoreEffectToNode()
    {
        if (spawnedEffect == null) return;
        if (spawnedEffect.transform.parent != transform) spawnedEffect.transform.SetParent(transform, false);
        if (hasEffectInitialPose)
        {
            spawnedEffect.transform.localPosition = initialEffectLocalPosition;
            spawnedEffect.transform.localRotation = initialEffectLocalRotation;
        }
        spawnedEffect.SetActive(gameObject.activeInHierarchy);
    }
    public void ShowTileEffect()
    {
        EnsureEffectCreated();
        if (spawnedEffect == null) return;
        if (currentTurret != null && keepEffectAfterTowerPlaced)
        {
            AttachEffectToTowerRotation();
            return;
        }
        RestoreEffectToNode();
        ConfigureParticleSimulation();
        if (!spawnedEffect.activeInHierarchy) return;
        foreach (ParticleSystem ps in spawnedEffect.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }
    }
    private Vector3 GetEffectPosition()
    {
        if (tileEffectAnchor != null) return tileEffectAnchor.position + tileEffectWorldOffset;
        string key = gameObject.scene.name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
        Vector3 position = transform.position;
        if (key == "stage2")
        {
            // BuildManager의 실제 설치 좌표와 같은 기준: Collider 중심 X/Z + Node 높이.
            position = GetSpawnPosition();
            position.y = transform.position.y;
        }
        return position + tileEffectWorldOffset;
    }
    private void EnsureEffectCreated()
    {
        if (spawnedEffect != null || tileEffectPrefab == null) return;
        spawnedEffect = Instantiate(tileEffectPrefab, GetEffectPosition(), Quaternion.identity, transform);
        initialEffectLocalPosition = spawnedEffect.transform.localPosition;
        initialEffectLocalRotation = spawnedEffect.transform.localRotation;
        hasEffectInitialPose = true;
        ConfigureParticleSimulation();
    }
    private void ConfigureParticleSimulation()
    {
        if (!useLocalParticleSimulation || spawnedEffect == null) return;
        foreach (ParticleSystem ps in spawnedEffect.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps == null) continue;
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
        }
    }
    public Vector3 GetSpawnPosition()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.center : transform.position;
    }
    private void OnMouseDown()
    {
        // 기존 프로젝트 정책: 단순 투명 Backdrop은 클릭을 차단하지 않습니다.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) { }
        if (currentTurret != null) return;
        if (TowerPlaceUI.Instance != null) TowerPlaceUI.Instance.OpenUI(this);
        else Debug.LogWarning("[Node] 씬에 TowerPlaceUI 인스턴스가 없습니다.", this);
    }
}
