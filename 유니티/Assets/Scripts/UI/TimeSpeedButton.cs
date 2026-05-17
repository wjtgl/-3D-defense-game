using UnityEngine;
using UnityEngine.UI;

/// 게임 배속 버튼 스크립트
/// TimeSpeed_Button 오브젝트에 붙임
public class TimeSpeedButton : MonoBehaviour
{
    [Header("배속 상태 이미지")]
    public GameObject timeSpeedOff; // x1 상태
    public GameObject timeSpeedOn;  // x2 상태

    [Header("배속 설정")]
    public float normalSpeed = 1f;
    public float fastSpeed = 2f;

    private bool isFast = false;

    void Start()
    {
        // TimeSpeed_On 활성화 상태 유지하면서 시작 시 Off 상태로 초기화
        SetSpeed(false);
    }

    public void OnClickTimeSpeed()
    {
        SetSpeed(!isFast);
    }

    void SetSpeed(bool fast)
    {
        isFast = fast;
        Time.timeScale = isFast ? fastSpeed : normalSpeed;

        timeSpeedOff.SetActive(!isFast);
        timeSpeedOn.SetActive(isFast);
    }
}