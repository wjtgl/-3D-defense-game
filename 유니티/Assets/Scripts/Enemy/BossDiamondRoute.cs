using System.Collections.Generic;
using UnityEngine;

// Stage 3 씬의 BossDiamondWaypoints 오브젝트에 부착합니다.
[DisallowMultipleComponent]
public class BossDiamondRoute : MonoBehaviour
{
    [Header("A 경로 / 기존 공통 경로")]
    [SerializeField] private Transform[] movementPoints = new Transform[2];

    [Header("B 경로 (선택 사항)")]
    [Tooltip("B에서 소환된 LOCKBIT 전용 경로. 비우면 기존 공통 경로를 사용합니다. 첫 포인트부터 이동합니다.")]
    [SerializeField] private Transform[] movementPointsB = new Transform[0];

    [Header("Scene 경로 표시")]
    [SerializeField] private bool showRouteGizmos = true;
    [SerializeField, Min(0.1f)] private float gizmoRadius = 0.5f;

    public bool HasCustomBRoute => movementPointsB != null && movementPointsB.Length > 0;

    public bool TryGetRoute(out Transform[] points, out string reason)
    {
        return TryGetRoute(0, out points, out reason);
    }

    public bool TryGetRoute(int pathIndex, out Transform[] points, out string reason)
    {
        points = null;
        reason = "";
        Transform[] selected = pathIndex == 1 && HasCustomBRoute ? movementPointsB : movementPoints;
        string routeName = pathIndex == 1 && HasCustomBRoute ? "B" : "A/공통";
        if (selected == null || selected.Length < 2)
        {
            reason = $"{routeName} Movement Points 배열을 최소 2개로 설정하세요.";
            return false;
        }
        var seen = new HashSet<Transform>();
        for (int i = 0; i < selected.Length; i++)
        {
            Transform point = selected[i];
            if (point == null)
            {
                reason = $"{routeName} Movement Points[{i}]가 비어 있습니다.";
                return false;
            }
            if (point == transform || !point.IsChildOf(transform))
            {
                reason = $"{routeName} Movement Points[{i}]의 '{point.name}'은 BossDiamondWaypoints의 자식이 아닙니다.";
                return false;
            }
            if (point.gameObject.scene != gameObject.scene)
            {
                reason = $"{routeName} Movement Points[{i}]의 '{point.name}'이 다른 씬에 있습니다.";
                return false;
            }
            if (!seen.Add(point))
            {
                reason = $"{routeName} Movement Points[{i}]에 같은 포인트가 중복되었습니다.";
                return false;
            }
        }
        points = (Transform[])selected.Clone();
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showRouteGizmos) return;
        DrawRoute(movementPoints, Color.cyan);
        if (HasCustomBRoute) DrawRoute(movementPointsB, Color.yellow);
    }

    private void DrawRoute(Transform[] route, Color color)
    {
        if (route == null) return;
        Gizmos.color = color;
        for (int i = 0; i < route.Length; i++)
        {
            if (route[i] == null) continue;
            Gizmos.DrawWireSphere(route[i].position, gizmoRadius);
            if (i + 1 < route.Length && route[i + 1] != null)
                Gizmos.DrawLine(route[i].position, route[i + 1].position);
        }
    }
}
