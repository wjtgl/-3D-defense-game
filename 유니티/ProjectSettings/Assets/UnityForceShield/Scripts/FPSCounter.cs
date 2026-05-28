using UnityEngine;

public class FPSCounter : MonoBehaviour
{
    private float deltaTime = 0.0f;

    void Update()
    {
        // 프레임 간격 시간을 누적 계산
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
    }

    void OnGUI()
    {
        int w = Screen.width, h = Screen.height;

        GUIStyle style = new GUIStyle();

        // FPS 글자 표시 구역 및 스타일 세팅
        Rect rect = new Rect(10, 10, w, h * 2 / 100);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = h * 2 / 50; // 해상도에 맞게 글자 크기 조절
        style.normal.textColor = Color.green; // 글자 색상 (녹색)

        // FPS 계산
        float msec = deltaTime * 1000.0f;
        float fps = 1.0f / deltaTime;
        string text = string.Format("{0:0.0} ms ({1:0.} fps)", msec, fps);

        // 화면에 출력
        GUI.Label(rect, text, style);
    }
}
