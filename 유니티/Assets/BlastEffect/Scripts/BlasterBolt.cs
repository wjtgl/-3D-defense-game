using UnityEngine;

/// <summary>
/// 발사된 볼트 하나의 이동 / 충돌 / 반환 로직.
/// BlasterBoltPool 에서 Get/Release 로 관리됩니다.
/// </summary>
[RequireComponent(typeof(TrailRenderer))]
public class BlasterBolt : MonoBehaviour
{
    // ── 런타임 상태 ───────────────────────────────────────
    private BlasterBoltData _data;
    private Vector3 _direction;
    private float _traveledDistance;
    private bool _active;

    // ── 컴포넌트 캐시 ─────────────────────────────────────
    private TrailRenderer _trail;
    private Light _flareLight;
    private Renderer _renderer;
    private MaterialPropertyBlock _mpb;

    // ── 초기화 ────────────────────────────────────────────
    private void Awake()
    {
        _trail = GetComponent<TrailRenderer>();
        _renderer = GetComponentInChildren<Renderer>();
        _mpb = new MaterialPropertyBlock();

        _flareLight = GetComponentInChildren<Light>();
        if (_flareLight == null)
        {
            var lo = new GameObject("FlareLight");
            lo.transform.SetParent(transform);
            lo.transform.localPosition = Vector3.zero;
            _flareLight = lo.AddComponent<Light>();
            _flareLight.type = LightType.Point;
        }
    }

    /// <summary>
    /// 풀에서 꺼낼 때 호출.
    /// </summary>
    public void Launch(Vector3 origin, Vector3 direction, BlasterBoltData data)
    {
        _data = data;
        _direction = direction.normalized;
        _traveledDistance = 0f;
        _active = true;

        transform.position = origin;
        transform.rotation = Quaternion.LookRotation(_direction);

        ApplyVisuals();

        _trail.Clear();
        _trail.enabled = true;
    }

    // ── 매 프레임 ─────────────────────────────────────────
    private void Update()
    {
        if (!_active) return;

        float step = _data.speed * Time.deltaTime;

        // 볼트 크기보다 약간 긴 거리로 SphereCast (레이캐스트보다 안정적)
        if (Physics.SphereCast(
                transform.position,
                _data.width * 0.5f,   // 볼트 굵기만큼 반경
                _direction,
                out RaycastHit hit,
                step + 0.05f,         // 조금 여유있게
                _data.hitLayers,
                QueryTriggerInteraction.Ignore))
        {
            HandleImpact(hit);
            return;
        }

        transform.position += _direction * step;
        _traveledDistance += step;

        if (_traveledDistance >= _data.maxRange)
            Deactivate();
    }

    // ── 충돌 처리 ─────────────────────────────────────────
    private void HandleImpact(RaycastHit hit)
    {
        // 임팩트 이펙트 스폰
        if (_data.impactData != null && BlasterImpactPool.Instance != null)
        {
            Vector3 normal = hit.normal != Vector3.zero ? hit.normal : -_direction;

            BlasterImpactPool.Instance.Spawn(
                hit.point,
                normal,
                _data.glowColor,
                _data.impactData
            );
        }

        Deactivate();
    }

    // ── 볼트 비활성화 ─────────────────────────────────────
    private void Deactivate()
    {
        _active = false;
        _trail.enabled = false;
        BlasterBoltPool.Instance.Release(this);
    }

    // ── 비주얼 적용 ───────────────────────────────────────
    private void ApplyVisuals()
    {
        transform.localScale = new Vector3(_data.width, _data.width, _data.length);

        if (_renderer != null)
        {
            _mpb.SetColor("_EmissionColor", _data.glowColor * _data.emissionIntensity);
            _mpb.SetColor("_BaseColor", _data.coreColor);
            _renderer.SetPropertyBlock(_mpb);
        }

        _trail.time = _data.trailTime;
        _trail.startWidth = _data.width * _data.trailStartWidthMult;
        _trail.endWidth = _data.width * _data.trailEndWidthMult;
        _trail.startColor = _data.trailColor;
        _trail.endColor = new Color(_data.trailColor.r, _data.trailColor.g,
                                       _data.trailColor.b, 0f);

        _flareLight.color = _data.flareColor;
        _flareLight.range = _data.flareRange;
        _flareLight.intensity = _data.flareIntensity;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!_active) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, _direction * 2f);
    }
#endif
}