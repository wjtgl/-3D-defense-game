using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;

// Stage Select 버튼 호버 애니메이션 스크립트
// 각 Stage 그룹 오브젝트(Stage 1, Stage 2, Stage 3)에 붙이고 Inspector에서 슬롯 연결
public class StageButtonHover : MonoBehaviour
{
    [Header("배경 오브젝트")]
    public GameObject unselectedButton;  // 평상시 보이는 배경 (Unselect_Panel)
    public GameObject selectedButton;    // 마우스 올렸을 때 보이는 배경 (Selected_Panel)

    [Header("텍스트 & 화살표")]
    public RectTransform stageText;      // 호버 시 왼쪽으로 이동할 텍스트 이미지
    public RectTransform arrow;          // 호버 시 오른쪽으로 이동할 화살표 이미지

    [Header("씬 전환")]
    public string sceneName;             // 예: Stage 1, Stage 2, Stage 3

    [Header("이동 수치")]
    public float textOffsetX = -290f;     // 텍스트가 왼쪽으로 얼마나 이동할지 (음수 = 왼쪽)
    public float arrowOffsetX = 350f;     // 화살표가 오른쪽으로 얼마나 이동할지 (양수 = 오른쪽)
    public float animSpeed = 8f;         // 이동 속도 (클수록 빠름)

    [Header("클릭 시 깜빡임 수치")]
    public float blinkInterval = 0.1f;   // 깜빡임 한 번의 간격 (초)
    public int blinkCount = 3;           // 총 깜빡임 횟수

    [Header("왼쪽 패널 Info 오브젝트")]
    // 호버 시 보여줄 스테이지 정보 패널 ? 각 Stage 그룹 오브젝트 Inspector에서 연결
    public GameObject stageInfo;

    private Vector2 textOrigin, textTarget;
    private Vector2 arrowOrigin, arrowTarget;
    private bool isHovered;
    private Coroutine moveCoroutine;

    void Start()
    {
        textOrigin = stageText.anchoredPosition;
        arrowOrigin = arrow.anchoredPosition;
        textTarget = textOrigin + new Vector2(textOffsetX, 0f);
        arrowTarget = arrowOrigin + new Vector2(arrowOffsetX, 0f);

        // 시작 시 초기 상태
        unselectedButton.SetActive(true);
        selectedButton.SetActive(false);
        arrow.gameObject.SetActive(false);

        // 시작 시 Info 패널 숨김
        if (stageInfo != null) stageInfo.SetActive(false);
    }

    // Event Trigger → PointerEnter
    public void OnHoverEnter()
    {
        isHovered = true;
        unselectedButton.SetActive(false);
        selectedButton.SetActive(true);
        arrow.gameObject.SetActive(true);
        PlayMove(textTarget, arrowTarget);

        // 해당 스테이지 Info 패널 표시
        if (stageInfo != null) stageInfo.SetActive(true);
    }

    // Event Trigger → PointerExit
    public void OnHoverExit()
    {
        isHovered = false;

        // 마우스 떼자마자 즉시 화살표 숨김. 원점까지 도달하는데 기다리지 않음
        arrow.gameObject.SetActive(false);
        unselectedButton.SetActive(true);
        selectedButton.SetActive(false);
        PlayMove(textOrigin, arrowOrigin);

        // Info 패널 숨김
        if (stageInfo != null) stageInfo.SetActive(false);
    }

    // Event Trigger → PointerClick
    // 깜빡임 후 씬 전환 처리
    public void OnClick()
    {
        StartCoroutine(BlinkThenLoad());
    }

    void PlayMove(Vector2 textDest, Vector2 arrowDest)
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(MoveToTarget(textDest, arrowDest));
    }

    IEnumerator MoveToTarget(Vector2 textDest, Vector2 arrowDest)
    {
        while (Vector2.Distance(stageText.anchoredPosition, textDest) > 0.5f)
        {
            stageText.anchoredPosition = Vector2.Lerp(stageText.anchoredPosition, textDest, Time.deltaTime * animSpeed);
            arrow.anchoredPosition = Vector2.Lerp(arrow.anchoredPosition, arrowDest, Time.deltaTime * animSpeed);
            yield return null;
        }
        stageText.anchoredPosition = textDest;
        arrow.anchoredPosition = arrowDest;
    }

    // 화살표 깜빡임 후 씬 전환
    IEnumerator BlinkThenLoad()
    {
        // 깜빡이는 동안 화살표 보이게 유지
        arrow.gameObject.SetActive(true);

        for (int i = 0; i < blinkCount; i++)
        {
            arrow.gameObject.SetActive(false);
            yield return new WaitForSeconds(blinkInterval);
            arrow.gameObject.SetActive(true);
            yield return new WaitForSeconds(blinkInterval);
        }

        // 깜빡임 끝난 후 씬 전환
        if (!string.IsNullOrEmpty(sceneName))
            SceneManager.LoadScene(sceneName);
    }
}