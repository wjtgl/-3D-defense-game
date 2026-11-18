using System;
using System.Collections.Generic;
using UnityEngine;

// Stage 3 씬의 BossDiamondWaypoints 오브젝트에 부착합니다.
[DisallowMultipleComponent]
public class BossDiamondRoute : MonoBehaviour
{
    [Header("공통 경로 / B 전용 경로가 없을 때 사용")]
    [SerializeField] private Transform[] movementPoints = new Transform[2];

    [Header("B 전용 경로 (선택 사항)")]
    [Tooltip("Stage 3은 B 경로를 사용합니다. 비우면 공통 경로를 사용합니다. B 전용 경로는 첫 포인트부터 이동합니다.")]
    [SerializeField] private Transform[] movementPointsB = new Transform[0];

    [Header("Scene 경로 표시")]
    [SerializeField] private bool showRouteGizmos = true;
    [SerializeField, Min(0.1f)] private float gizmoRadius = 0.5f;

    public bool HasCustomBRoute =>
        movementPointsB != null && movementPointsB.Length > 0;

    private bool IsStage3Scene()
    {
        string sceneName = gameObject.scene.name
            .Replace(" ", "").Replace("_", "");
        return string.Equals(sceneName, "Stage3", StringComparison.OrdinalIgnoreCase);
    }

    public bool TryGetRoute(out Transform[] points, out string reason)
    {
        return TryGetRoute(IsStage3Scene() ? 1 : 0, out points, out reason);
    }

    public bool TryGetRoute(int pathIndex, out Transform[] points, out string reason)
    {
        points = null;
        reason = "";

        // Stage 3에서는 호출자가 A를 요청해도 B용 이동 경로를 선택합니다.
        // 실제 스폰 위치는 Waypoints가 결정합니다.
        if (IsStage3Scene())
            pathIndex = 1;

        if (pathIndex != 0 && pathIndex != 1)
        {
            reason = $"경로 번호 오류: {pathIndex}. 0=A, 1=B만 사용할 수 있습니다.";
            return false;
        }

        bool useCustomBRoute = pathIndex == 1 && HasCustomBRoute;
        Transform[] selected = useCustomBRoute ? movementPointsB : movementPoints;
        string routeName = useCustomBRoute ? "B 전용" : "공통";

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

        if (IsStage3Scene())
        {
            // Stage 3에서 실제 선택되는 경로만 노란색으로 표시합니다.
            DrawRoute(HasCustomBRoute ? movementPointsB : movementPoints, Color.yellow);
            return;
        }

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
