using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 블래스터 볼트 오브젝트 풀.
/// Unity 6 내장 ObjectPool&lt;T&gt; 사용 — 별도 임포트 불필요.
/// 씬에 싱글턴으로 배치하거나, BlasterTower 에서 자동 생성됩니다.
/// </summary>
public class BlasterBoltPool : MonoBehaviour
{
    public static BlasterBoltPool Instance { get; private set; }

    [Tooltip("풀링할 볼트 프리팹")]
    public BlasterBolt boltPrefab;

    [Tooltip("풀 초기 크기")]
    public int defaultCapacity = 30;

    [Tooltip("풀 최대 크기 (초과 시 즉시 Destroy)")]
    public int maxSize = 200;

    private ObjectPool<BlasterBolt> _pool;

    // ── 싱글턴 & 풀 초기화 ───────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _pool = new ObjectPool<BlasterBolt>(
            createFunc: CreateBolt,
            actionOnGet: OnGet,
            actionOnRelease: OnRelease,
            actionOnDestroy: OnPoolDestroy,
            collectionCheck: false,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize
        );
    }

    // ── 풀 API ────────────────────────────────────────────
    public BlasterBolt Get() => _pool.Get();

    public void Release(BlasterBolt bolt) => _pool.Release(bolt);

    // ── 내부 콜백 ─────────────────────────────────────────
    private BlasterBolt CreateBolt()
    {
        var go = Instantiate(boltPrefab, transform);
        go.gameObject.SetActive(false);
        return go;
    }

    private void OnGet(BlasterBolt bolt)
    {
        bolt.gameObject.SetActive(true);
    }

    private void OnRelease(BlasterBolt bolt)
    {
        bolt.gameObject.SetActive(false);
    }

    private void OnPoolDestroy(BlasterBolt bolt)
    {
        if (bolt != null) Destroy(bolt.gameObject);
    }
}