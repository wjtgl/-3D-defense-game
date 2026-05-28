using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// 타워 설치 UI 팝업을 관리하는 스크립트
/// Canvas 안의 TowerPlaceUI 오브젝트에 붙임
public class TowerPlaceUI : MonoBehaviour
{
    public static TowerPlaceUI Instance;

    [Header("UI 패널 (팝업 전체)")]
    public GameObject uiPanel;
    public Button backdropButton; // 바깥 클릭 감지용 투명 버튼

    [Header("타워 슬롯 버튼 배열")] // Inspector에서 순서대로 연결
    public Button[] towerButtons;
    public Image[] towerIcons;
    public TextMeshProUGUI[] towerNameTexts;
    public TextMeshProUGUI[] towerCostTexts;

    [Header("설치할 타워 ID 목록")] // DataManager의 towerTable ID와 일치시킬 것 (예: 10000, 10005...)
    public int[] towerIDList;

    [Header("설치될 타워 크기")]
    public float towerScale = 1f;

    // 외부에서 UI 열림 여부 확인용
    public bool IsUIOpen { get; private set; }

    private Node selectedNode;          // 현재 선택된 노드
    private Vector3 tileClickPosition;  // 타워가 설치될 정확한 위치
    private CenterTowerClick centerTowerClick;

    void Awake()
    {
        // 싱글톤: 씬에 하나만 존재하도록 보장
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // 시작 시 팝업 숨김
        uiPanel.SetActive(false);
        centerTowerClick = FindFirstObjectByType<CenterTowerClick>();

        // 투명 배경 버튼 클릭 시 UI 닫기
        if (backdropButton != null)
        {
            backdropButton.interactable = false;
            backdropButton.onClick.AddListener(CloseUI);
        }

        // 클로저 버그 방지: 루프 변수를 지역변수로 캡처
        for (int i = 0; i < towerButtons.Length; i++)
        {
            int capturedIndex = i;
            towerButtons[capturedIndex].onClick.RemoveAllListeners();
            towerButtons[capturedIndex].onClick.AddListener(() => OnTowerSelected(capturedIndex));
        }
    }

    /// Node 클릭 시 호출 → UI 열기
    public void OpenUI(Node node)
    {
        selectedNode = node;
        IsUIOpen = true;

        // 마우스 클릭 위치를 Raycast로 계산 (Y는 노드 높이 고정)
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            tileClickPosition = new Vector3(
                hit.point.x,
                node.transform.position.y,
                hit.point.z
            );
        }
        else
        {
            tileClickPosition = node.transform.position;
        }

        uiPanel.SetActive(true);
        RefreshUI();

        // 타일 클릭과 동시에 BackDrop이 눌리는 것을 방지
        if (backdropButton != null)
        {
            backdropButton.interactable = false;
            StartCoroutine(EnableBackdropNextFrame());
        }
    }

    /// 한 프레임 대기 후 BackDrop 활성화
    IEnumerator EnableBackdropNextFrame()
    {
        // 마우스 버튼을 완전히 뗄 때까지 대기
        yield return new WaitUntil(() => Input.GetMouseButtonUp(0));
        yield return null;
        if (backdropButton != null)
            backdropButton.interactable = true;
    }

    /// UI 닫기 및 상태 초기화
    public void CloseUI()
    {
        uiPanel.SetActive(false);
        IsUIOpen = false;
        selectedNode = null;

        // BackDrop 비활성화 초기화
        if (backdropButton != null)
            backdropButton.interactable = false;

        // 타일 숨기기
        if (centerTowerClick != null)
            centerTowerClick.CloseTiles();
    }

    /// 각 슬롯의 이름, 비용 텍스트 갱신
    /// DataManager에서 ID로 데이터 조회
    void RefreshUI()
    {
        for (int i = 0; i < towerButtons.Length; i++)
        {
            if (i >= towerIDList.Length)
            {
                towerButtons[i].interactable = false;
                continue;
            }

            TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerIDList[i]);
            if (data == null)
            {
                Debug.Log($"슬롯 {i}: TowerData ID {towerIDList[i]} 찾을 수 없음");
                towerButtons[i].interactable = false;
                continue;
            }

            // 현재 금액과 비용 확인용 로그
            Debug.Log($"슬롯 {i}: {data.Tower_Name} | Place_Cost: {data.Place_Cost} | currentGold: {MoneyManager.instance.currentGold} | CanAfford: {MoneyManager.instance.CanAfford(data.Place_Cost)}");

            if (towerNameTexts.Length > i && towerNameTexts[i] != null)
                towerNameTexts[i].text = data.Tower_Name;

            if (towerCostTexts.Length > i && towerCostTexts[i] != null)
                towerCostTexts[i].text = $"{data.Place_Cost}";

            towerButtons[i].interactable = MoneyManager.instance.CanAfford(data.Place_Cost);
        }
    }

    /// Buy_Button 클릭 시 호출 → 타워 설치
    void OnTowerSelected(int index)
    {
        // DataManager에서 선택한 타워 데이터 조회
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerIDList[index]);
        if (data == null)
        {
            Debug.Log("타워 데이터를 찾을 수 없습니다.");
            return;
        }

        // 잔액 부족 체크
        if (!MoneyManager.instance.CanAfford(data.Place_Cost))
        {
            Debug.Log("돈이 부족합니다.");
            return;
        }

        // 이미 타워가 있는 노드면 설치 불가
        if (selectedNode.currentTurret != null)
        {
            Debug.Log("이미 타워가 설치된 타일입니다.");
            return;
        }

        // 타워 생성 위치: XZ는 클릭 위치, Y는 노드 높이로 고정
        Vector3 spawnPos = new Vector3(
            tileClickPosition.x,
            selectedNode.transform.position.y,
            tileClickPosition.z
        );

        // BuildManager를 통해 타워 설치 (ID와 클릭 위치 전달)
        BuildManager.instance.SpawnSingleTurret(selectedNode, spawnPos, data.ID);

        Debug.Log($"{data.Tower_Name} 설치 완료 | 위치: {spawnPos}");

        CloseUI();
    }
}