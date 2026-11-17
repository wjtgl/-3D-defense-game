using UnityEngine;
using UnityEngine.EventSystems;

public class Node : MonoBehaviour
{
    [HideInInspector] public GameObject currentTurret;

    [Header("타일 이펙트")]
    public GameObject tileEffectPrefab;
    [Tooltip("회전 후에도 파티클이 제자리(월드 공간)에 남지 않도록 Local 공간을 사용합니다.")]
    public bool useLocalParticleSimulation = true;

    [Header("설치된 타워 이펙트 유지")]
    [Tooltip("타워를 설치한 뒤 Node/TowerTiles가 꺼져도 이펙트를 회전대의 자식으로 옮겨 유지합니다. 설치 가능 타일만 표시하고 싶으면 끄세요.")]
    public bool keepEffectAfterTowerPlaced = true;
    public bool showEffectDebugLog = false;

    private GameObject spawnedEffect;
    private MeshRenderer nodeMesh;
    private Vector3 initialEffectLocalPosition;
    private Quaternion initialEffectLocalRotation;
    private bool hasEffectInitialPose;
    private bool warnedMissingRotator;
    private TowerRotator cachedRotator;

    private void Awake()
    {
        nodeMesh = GetComponent<MeshRenderer>();
    }

    private void OnEnable()
    {
        if (nodeMesh != null)
            nodeMesh.enabled = false;

        if (currentTurret != null && keepEffectAfterTowerPlaced)
            AttachEffectToTowerRotation();
        else
            ShowTileEffect();
    }

    private void OnDisable()
    {
        if (currentTurret != null && keepEffectAfterTowerPlaced)
        {
            // CenterTowerClick이 설치된 Node를 꺼도 이펙트는 계속 보이게 분리합니다.
            AttachEffectToTowerRotation();
        }
        else if (spawnedEffect != null && spawnedEffect.transform.parent == transform)
        {
            spawnedEffect.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        // BuildManager가 currentTurret을 설정한 바로 그 프레임에도 대응합니다.
        if (currentTurret != null && keepEffectAfterTowerPlaced)
        {
            AttachEffectToTowerRotation();
        }
        else if (currentTurret == null && spawnedEffect != null &&
                 spawnedEffect.transform.parent != transform)
        {
            RestoreEffectToNode();
        }
    }

    // CenterTowerClick에서도 설치된 Node를 숨기기 전에 호출합니다.
    public void AttachEffectToTowerRotation(TowerRotator preferredRotator = null)
    {
        if (!keepEffectAfterTowerPlaced || currentTurret == null)
            return;

        EnsureEffectCreated();
        if (spawnedEffect == null)
            return;

        // CenterTowerClick이 직접 전달한 회전대를 우선 사용하고 기억한다.
        // Node가 회전대의 자식이 아닌 씬에서도 다음 프레임에 부모가 다시 바뀌지 않는다.
        if (preferredRotator != null)
            cachedRotator = preferredRotator;

        TowerRotator rotator = cachedRotator;
        if (rotator == null)
            rotator = GetComponentInParent<TowerRotator>(true);
        if (rotator == null)
            rotator = currentTurret.GetComponentInParent<TowerRotator>(true);
        if (rotator != null)
            cachedRotator = rotator;

        Transform targetParent = rotator != null ? rotator.transform : currentTurret.transform;
        if (rotator == null && !warnedMissingRotator)
        {
            warnedMissingRotator = true;
            Debug.LogWarning($"[Node] {name}: TowerRotator를 찾지 못해 타워에 이펙트를 연결합니다. 회전대 계층을 확인하세요.", this);
        }

        if (spawnedEffect.transform.parent != targetParent)
        {
            // 월드 위치 유지 후 회전대의 자식이 되므로 Q/E 회전과 함께 회전합니다.
            spawnedEffect.transform.SetParent(targetParent, true);
            ConfigureParticleSimulation();

            if (showEffectDebugLog)
                Debug.Log($"[Node] {name}: 이펙트를 '{targetParent.name}' 아래로 이동 (설치 타워 {currentTurret.name})", this);
        }

        if (!spawnedEffect.activeSelf)
            spawnedEffect.SetActive(true);
    }

    // 타워 파괴 등으로 빈 Node가 된 후 다시 설치용 타일로 복구합니다.
    public void RestoreEffectToNode()
    {
        if (spawnedEffect == null)
            return;

        if (spawnedEffect.transform.parent != transform)
            spawnedEffect.transform.SetParent(transform, false);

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
        if (spawnedEffect == null)
            return;

        // 이미 설치된 타워의 지속 이펙트를 설치 타일로 되돌리지 않습니다.
        if (currentTurret != null && keepEffectAfterTowerPlaced)
        {
            AttachEffectToTowerRotation();
            return;
        }

        RestoreEffectToNode();
        ConfigureParticleSimulation();

        if (!spawnedEffect.activeInHierarchy)
            return;

        ParticleSystem[] particles = spawnedEffect.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in particles)
        {
            if (ps == null) continue;
            ps.Clear(true);
            ps.Play(true);
        }
    }

    private void EnsureEffectCreated()
    {
        if (spawnedEffect != null || tileEffectPrefab == null)
            return;

        spawnedEffect = Instantiate(tileEffectPrefab, transform.position,
            Quaternion.identity, transform);

        initialEffectLocalPosition = spawnedEffect.transform.localPosition;
        initialEffectLocalRotation = spawnedEffect.transform.localRotation;
        hasEffectInitialPose = true;
        ConfigureParticleSimulation();
    }

    private void ConfigureParticleSimulation()
    {
        if (!useLocalParticleSimulation || spawnedEffect == null)
            return;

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
        // 기존의 투명 Backdrop 통과 처리 유지.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // 단순한 투명 패널은 클릭을 차단하지 않습니다.
        }

        if (currentTurret != null)
            return;

        if (TowerPlaceUI.Instance != null)
            TowerPlaceUI.Instance.OpenUI(this);
        else
            Debug.LogWarning("[Node] 씬에 TowerPlaceUI 인스턴스가 없습니다.", this);
    }
}
