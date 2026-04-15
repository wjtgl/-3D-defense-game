using UnityEngine;

public class Waypoints : MonoBehaviour
{
    public static Transform[] points;

    // Awake는 Start보다 먼저 실행됩니다.
    void Awake()
    {
        points = new Transform[transform.childCount];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = transform.GetChild(i);
        }

        // 포인트가 제대로 들어왔는지 확인용 로그
        if (points.Length == 0)
        {
            Debug.LogError("Waypoints의 자식 오브젝트가 없습니다! 부모-자식 관계를 확인하세요.");
        }
        else
        {
            Debug.Log(points.Length + "개의 웨이포인트를 성공적으로 로드했습니다.");
        }
    }

}
