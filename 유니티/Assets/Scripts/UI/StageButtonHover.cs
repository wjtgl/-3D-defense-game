using UnityEngine;

// 각 스테이지 카드 패널(Stage1_Panel 등)에 붙이는 호버 스크립트
// 실제 애니메이션은 StageSelectManager가 담당
// Event Trigger → PointerEnter: OnHoverEnter / PointerExit: OnHoverExit / PointerClick: OnClick 연결
public class StageButtonHover : MonoBehaviour
{
    [Header("이 카드의 스테이지 번호 (1, 2, 3)")]
    public int stageIndex = 1;

    // Event Trigger → PointerEnter
    public void OnHoverEnter()
    {
        // 잠금 상태면 hover 효과 없음
        if (StageSelectManager.Instance == null) return;
        if (!StageSelectManager.Instance.IsStageUnlocked(stageIndex)) return;

        StageSelectManager.Instance.OnStageHoverEnter(stageIndex);
    }

    // Event Trigger → PointerExit
    public void OnHoverExit()
    {
        if (StageSelectManager.Instance == null) return;
        if (!StageSelectManager.Instance.IsStageUnlocked(stageIndex)) return;

        StageSelectManager.Instance.OnStageHoverExit(stageIndex);
    }

    // Event Trigger → PointerClick
    public void OnClick()
    {
        if (StageSelectManager.Instance == null) return;
        StageSelectManager.Instance.OnStageClicked(stageIndex);
    }
}