using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class BlasterImpact : MonoBehaviour
{
    private ParticleSystem _ps;
    private ParticleSystem.MainModule _main;
    private ParticleSystem.ColorOverLifetimeModule _col;
    private ParticleSystem.LimitVelocityOverLifetimeModule _limitVel; // ← 추가
    private Light _flashLight;
    private BlasterImpactData _data;
    private Color _resolvedColor;

    private void Awake()
    {
        _ps = GetComponent<ParticleSystem>();
        _main = _ps.main;
        _col = _ps.colorOverLifetime;
        _limitVel = _ps.limitVelocityOverLifetime; // ← 추가

        var emission = _ps.emission;
        _main.playOnAwake = false;
        _main.loop = false;
        emission.enabled = false;

        _flashLight = GetComponentInChildren<Light>();
        if (_flashLight == null)
        {
            var lo = new GameObject("FlashLight");
            lo.transform.SetParent(transform);
            lo.transform.localPosition = Vector3.zero;
            _flashLight = lo.AddComponent<Light>();
            _flashLight.type = LightType.Point;
        }
        _flashLight.enabled = false;
    }

    public void Play(Vector3 position, Vector3 normal,
                     Color boltGlowColor, BlasterImpactData data)
    {
        _data = data;
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(normal);
        _resolvedColor = data.inheritBoltColor ? boltGlowColor : data.impactColor;

        ApplyParticleSettings();
        _ps.Play();
        _ps.Emit(_data.particleCount);
        StartCoroutine(FlashRoutine());
        StartCoroutine(AutoReturnRoutine());
    }

    private void ApplyParticleSettings()
    {
        _main.startLifetime = _data.lifetime;
        _main.startColor = new ParticleSystem.MinMaxGradient(_resolvedColor);
        _main.startSize = new ParticleSystem.MinMaxCurve(_data.minSize, _data.maxSize);
        _main.gravityModifier = 0.5f;
        _main.simulationSpace = ParticleSystemSimulationSpace.World;

        // ── 속도: burstDistance / lifetime 으로 자동 계산 ──
        float maxSpd = _data.burstDistance / _data.lifetime;
        _main.startSpeed = new ParticleSystem.MinMaxCurve(maxSpd * 0.3f, maxSpd);

        // ── Limit Velocity: 최대 거리 도달하면 속도 강제 감쇄 ──
        _limitVel.enabled = true;
        _limitVel.separateAxes = false;
        _limitVel.limit = new ParticleSystem.MinMaxCurve(maxSpd * 0.1f);
        _limitVel.dampen = 0.8f; // 감쇄 강도 (0~1, 클수록 빨리 멈춤)
        _limitVel.space = ParticleSystemSimulationSpace.World;

        // ── Color over Lifetime ──
        _col.enabled = true;
        _col.color = new ParticleSystem.MinMaxGradient(_data.colorOverLifetime);

        // ── Shape ──
        var shape = _ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;
        shape.radiusThickness = 0f;

        // ── Renderer Billboard ──
        var renderer = _ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    private IEnumerator FlashRoutine()
    {
        _flashLight.color = _resolvedColor;
        _flashLight.range = _data.flashRange;
        _flashLight.intensity = _data.flashIntensity;
        _flashLight.enabled = true;

        float t = 0f;
        while (t < _data.flashDuration)
        {
            t += Time.deltaTime;
            _flashLight.intensity = _data.flashIntensity * (1f - t / _data.flashDuration);
            yield return null;
        }
        _flashLight.enabled = false;
    }

    private IEnumerator AutoReturnRoutine()
    {
        yield return new WaitForSeconds(_data.lifetime + 0.1f);
        BlasterImpactPool.Instance.Release(this);
    }
}