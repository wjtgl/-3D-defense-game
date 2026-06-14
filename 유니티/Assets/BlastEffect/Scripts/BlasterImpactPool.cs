using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 임팩트 이펙트 오브젝트 풀.
/// 씬에 싱글턴으로 배치합니다.
/// </summary>
public class BlasterImpactPool : MonoBehaviour
{
    public static BlasterImpactPool Instance { get; private set; }

    [Tooltip("풀링할 임팩트 프리팹")]
    public BlasterImpact impactPrefab;

    [Range(5, 100)] public int defaultCapacity = 20;
    [Range(10, 300)] public int maxSize = 100;

    private ObjectPool<BlasterImpact> _pool;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _pool = new ObjectPool<BlasterImpact>(
            createFunc: () => Instantiate(impactPrefab, transform),
            actionOnGet: fx => fx.gameObject.SetActive(true),
            actionOnRelease: fx => fx.gameObject.SetActive(false),
            actionOnDestroy: fx => { if (fx) Destroy(fx.gameObject); },
            collectionCheck: false,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize
        );
    }

    /// <summary>
    /// 임팩트 이펙트를 가져와서 바로 재생합니다.
    /// </summary>
    public void Spawn(Vector3 position, Vector3 normal,
                      Color boltGlowColor, BlasterImpactData data)
    {
        if (data == null) return;
        var fx = _pool.Get();
        fx.Play(position, normal, boltGlowColor, data);
    }

    public void Release(BlasterImpact fx) => _pool.Release(fx);
}