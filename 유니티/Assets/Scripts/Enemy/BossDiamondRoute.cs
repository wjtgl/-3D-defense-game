using System.Collections.Generic;
using UnityEngine;

// 스테이지 3 씬의 BossDiamondWaypoints 부모에만 부착합니다.
// LOCKBIT 프리팹에 씬 Transform을 직접 저장할 수 없기 때문에,
// 씬 부모가 정확한 포인트 참조를 보유하고 보스가 이를 읽어갑니다.
[DisallowMultipleComponent]
public class BossDiamondRoute : MonoBehaviour
{
    [Header("LOCKBIT 이동 순서 (Inspector에서 자식을 직접 드래그)")]
    [Tooltip("기본 2개: Element 0 → Element 1 → Element 0 반복. 3개 이상도 가능합니다.")]
    [SerializeField] private Transform[] movementPoints = new Transform[2];

    [Header("Scene 경로 표시")]
    [SerializeField] private bool showRouteGizmos = true;
    [SerializeField, Min(0.1f)] private float gizmoRadius = 0.5f;

    public bool TryGetRoute(out Transform[] points, out string reason)
    {
        points = null;
        reason = "";
        if (movementPoints == null || movementPoints.Length < 2)
        {
            reason = "Movement Points 배열을 최소 2개로 설정하세요.";
            return false;
        }

        var seen = new HashSet<Transform>();
        for (int i = 0; i < movementPoints.Length; i++)
        {
            Transform point = movementPoints[i];
            if (point == null)
            {
                reason = $"Movement Points[{i}]가 비어 있습니다.";
                return false;
            }
            if (!point.IsChildOf(transform) || point == transform)
            {
                reason = $"Movement Points[{i}]의 '{point.name}'은 BossDiamondWaypoints의 자식이 아닙니다.";
                return false;
            }
            if (point.gameObject.scene != gameObject.scene)
            {
                reason = $"Movement Points[{i}]의 '{point.name}'이 다른 씬에 있습니다.";
                return false;
            }
            if (!seen.Add(point))
            {
                reason = $"Movement Points[{i}]가 같은 포인트를 중복 참조합니다: '{point.name}'.";
                return false;
            }
        }

        points = (Transform[])movementPoints.Clone();
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showRouteGizmos || movementPoints == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < movementPoints.Length; i++)
        {
            Transform point = movementPoints[i];
            if (point == null) continue;
            Gizmos.DrawWireSphere(point.position, gizmoRadius);
            if (movementPoints.Length > 1)
            {
                Transform next = movementPoints[(i + 1) % movementPoints.Length];
                if (next != null) Gizmos.DrawLine(point.position, next.position);
            }
        }
    }
}
