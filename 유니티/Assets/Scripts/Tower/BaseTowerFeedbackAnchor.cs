using UnityEngine;

// 기지 회전축과 별개로 피격 이펙트 / 쿨타임 UI의 시각적 중심을 제공합니다.
[DisallowMultipleComponent]
public class BaseTowerFeedbackAnchor : MonoBehaviour
{
    [Header("Stage 2 중앙 모델 (비우면 middletower_2_1 검색)")]
    public Transform centralModel;
    [Header("선택 사항: 직접 배치한 표시 지점")]
    public Transform damagePoint;
    [Tooltip("UI의 World Offset을 더하기 전 기준점입니다.")]
    public Transform cooldownPoint;
    [Header("자동 중심 높이 (모델 바닥 0 / 상단 1)")]
    [Range(0f, 1f)] public float modelCenterHeight = 0.5f;
    public Vector3 damageWorldOffset = Vector3.zero;

    private Vector3 centerLocal;
    private bool hasCenter;
    public bool IsStage2 => gameObject.scene.name.Replace(" ", "").Replace("_", "").ToLowerInvariant() == "stage2";
    public Vector3 DamageWorldPosition =>
        (damagePoint != null ? damagePoint.position : VisualCenterWorld) + damageWorldOffset;
    public Vector3 CooldownBaseWorldPosition => cooldownPoint != null ? cooldownPoint.position : VisualCenterWorld;
    private Vector3 VisualCenterWorld
    {
        get
        {
            if (!hasCenter) RebuildCenter();
            return hasCenter ? transform.TransformPoint(centerLocal) : transform.position;
        }
    }
    private void Awake() { RebuildCenter(); }
    private void OnValidate() { hasCenter = false; }

    [ContextMenu("모델 중심 다시 계산")]
    public void RebuildCenter()
    {
        hasCenter = false;
        if (centralModel == null)
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child.name == "middletower_2_1" && child.gameObject.activeInHierarchy)
                { centralModel = child; break; }
        Transform root = centralModel != null ? centralModel : transform;
        Bounds bounds = default;
        bool found = false;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) ||
                renderer.GetComponentInParent<Node>(true) != null ||
                renderer.GetComponentInParent<Turret>(true) != null) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (!found) return;
        Vector3 center = bounds.center;
        center.y = Mathf.Lerp(bounds.min.y, bounds.max.y, modelCenterHeight);
        centerLocal = transform.InverseTransformPoint(center);
        hasCenter = true;
    }
}
