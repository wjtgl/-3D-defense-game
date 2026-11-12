
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// 타워 설치 UI 팝업 관리
/// CanvasGroup을 이용해 UI를 숨기므로
/// UI 관리자 오브젝트 자체가 비활성화되지 않음.
/// </summary>
public class TowerPlaceUI : MonoBehaviour
{
    public static TowerPlaceUI Instance;

    [Header("UI 패널")]
    public GameObject uiPanel;
    public Button backdropButton;

    [Header("타워 슬롯")]
    public Button[] towerButtons;
    public Image[] towerIcons;
    public TextMeshProUGUI[] towerNameTexts;
    public TextMeshProUGUI[] towerCostTexts;

    [Header("설치할 타워 ID")]
    public int[] towerIDList;

    [Header("타워 크기")]
    public float towerScale = 1f;

    public bool IsUIOpen { get; private set; }

    private Node selectedNode;
    private Vector3 tileClickPosition;

    private CenterTowerClick centerTowerClick;
    private CanvasGroup panelCanvasGroup;

    private Coroutine backdropCoroutine;

    // --------------------------------------------------
    // 초기화
    // --------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        InitializePanel();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        StopBackdropCoroutine();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        AutoRebind();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoRebind();
    }

    // --------------------------------------------------
    // UI 패널 초기화
    // --------------------------------------------------

    private void InitializePanel()
    {
        if (uiPanel == null)
        {
            Debug.LogError(
                "[TowerPlaceUI] UI Panel이 연결되지 않았습니다."
            );
            return;
        }

        // UI 패널에 CanvasGroup 확보
        panelCanvasGroup = uiPanel.GetComponent<CanvasGroup>();

        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = uiPanel.AddComponent<CanvasGroup>();
        }

        // 자기 자신을 비활성화하지 않고 CanvasGroup으로 숨김
        SetPanelVisible(false);
    }

    private void SetPanelVisible(bool visible)
    {
        if (uiPanel == null)
            return;

        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = uiPanel.GetComponent<CanvasGroup>();

            if (panelCanvasGroup == null)
                panelCanvasGroup = uiPanel.AddComponent<CanvasGroup>();
        }

        panelCanvasGroup.alpha = visible ? 1f : 0f;
        panelCanvasGroup.interactable = visible;
        panelCanvasGroup.blocksRaycasts = visible;
    }

    // --------------------------------------------------
    // 이벤트 재연결
    // --------------------------------------------------

    public void AutoRebind()
    {
        Instance = this;

        centerTowerClick =
            FindFirstObjectByType<CenterTowerClick>();

        if (uiPanel == null)
        {
            uiPanel = GameObject.Find("TowerPlaceUI_Panel");

            if (uiPanel == null)
                uiPanel = GameObject.Find("TowerPlacePanel");
        }

        InitializePanel();

        // UI 초기화
        CloseUI();

        // 바깥 클릭 버튼 연결
        if (backdropButton != null)
        {
            backdropButton.onClick.RemoveAllListeners();
            backdropButton.onClick.AddListener(CloseUI);

            backdropButton.interactable = true;
            backdropButton.gameObject.SetActive(false);
        }

        // 타워 슬롯 버튼 연결
        if (towerButtons == null)
            return;

        for (int i = 0; i < towerButtons.Length; i++)
        {
            if (towerButtons[i] == null)
                continue;

            int index = i;

            towerButtons[i].onClick.RemoveAllListeners();

            towerButtons[i].onClick.AddListener(
                () => OnTowerSelected(index)
            );
        }

        Debug.Log("[TowerPlaceUI] UI 이벤트 연결 완료");
    }

    // --------------------------------------------------
    // UI 열기
    // --------------------------------------------------

    public void OpenUI(Node node)
    {
        if (node == null || uiPanel == null)
            return;

        if (IsUIOpen)
            return;

        if (!node.gameObject.activeInHierarchy)
            return;

        if (node.currentTurret != null)
            return;

        selectedNode = node;
        IsUIOpen = true;

        // 설치 위치 계산
        if (Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(
                Input.mousePosition
            );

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
        }
        else
        {
            tileClickPosition = node.transform.position;
        }

        // 이전 배경 버튼 비활성화
        StopBackdropCoroutine();

        if (backdropButton != null)
            backdropButton.gameObject.SetActive(false);

        // UI 표시
        SetPanelVisible(true);

        // 데이터 갱신
        RefreshUI();

        // 현재 클릭이 완전히 끝난 후 배경 버튼 활성화
        backdropCoroutine = StartCoroutine(
            EnableBackdropNextFrame()
        );

        Debug.Log(
            "[TowerPlaceUI] 설치 UI 열림 : " + node.name
        );
    }

    // --------------------------------------------------
    // 바깥 클릭 버튼 활성화
    // --------------------------------------------------

    private IEnumerator EnableBackdropNextFrame()
    {
        // UI를 연 마우스 클릭이 끝날 때까지 대기
        yield return new WaitUntil(
            () => !Input.GetMouseButton(0)
        );

        // UI 이벤트 처리 완료 대기
        yield return new WaitForEndOfFrame();

        // 한 프레임 추가 대기
        yield return null;

        if (this != null &&
            IsUIOpen &&
            backdropButton != null)
        {
            backdropButton.gameObject.SetActive(true);

            Debug.Log(
                "[TowerPlaceUI] Backdrop 활성화 완료"
            );
        }

        backdropCoroutine = null;
    }

    private void StopBackdropCoroutine()
    {
        if (backdropCoroutine != null)
        {
            StopCoroutine(backdropCoroutine);
            backdropCoroutine = null;
        }
    }

    // --------------------------------------------------
    // UI 닫기
    // --------------------------------------------------

    public void CloseUI()
    {
        StopBackdropCoroutine();

        // 배경 버튼 비활성화
        if (backdropButton != null)
            backdropButton.gameObject.SetActive(false);

        // CanvasGroup으로 UI 숨김
        SetPanelVisible(false);

        IsUIOpen = false;
        selectedNode = null;

        // 설치 타일 닫기
        if (centerTowerClick == null)
        {
            centerTowerClick =
                FindFirstObjectByType<CenterTowerClick>();
        }

        if (centerTowerClick != null)
            centerTowerClick.CloseTiles();

        Debug.Log("[TowerPlaceUI] 설치 UI 닫힘");
    }

    // --------------------------------------------------
    // UI 데이터 갱신
    // --------------------------------------------------

    private void RefreshUI()
    {
        if (DataManager.instance == null ||
            DataManager.instance.towerTable == null ||
            MoneyManager.instance == null)
        {
            Debug.LogWarning(
                "[TowerPlaceUI] 데이터 또는 MoneyManager가 없습니다."
            );

            return;
        }

        if (towerButtons == null || towerIDList == null)
            return;

        for (int i = 0; i < towerButtons.Length; i++)
        {
            if (towerButtons[i] == null)
                continue;

            if (i >= towerIDList.Length)
            {
                towerButtons[i].interactable = false;
                continue;
            }

            TowerData data =
                DataManager.instance.towerTable.Find(
                    x => x.ID == towerIDList[i]
                );

            if (data == null)
            {
                towerButtons[i].interactable = false;
                continue;
            }

            // 타워 이름
            if (towerNameTexts != null &&
                i < towerNameTexts.Length &&
                towerNameTexts[i] != null)
            {
                towerNameTexts[i].text = data.Tower_Name;
            }

            // 타워 비용
            if (towerCostTexts != null &&
                i < towerCostTexts.Length &&
                towerCostTexts[i] != null)
            {
                towerCostTexts[i].text =
                    data.Place_Cost.ToString();
            }

            // 구매 가능 여부
            towerButtons[i].interactable =
                MoneyManager.instance.CanAfford(
                    data.Place_Cost
                );
        }
    }

    // --------------------------------------------------
    // 타워 선택 및 설치
    // --------------------------------------------------

    private void OnTowerSelected(int index)
    {
        if (selectedNode == null ||
            DataManager.instance == null ||
            DataManager.instance.towerTable == null ||
            MoneyManager.instance == null ||
            BuildManager.instance == null)
        {
            CloseUI();
            return;
        }

        if (towerIDList == null ||
            index < 0 ||
            index >= towerIDList.Length)
        {
            return;
        }

        // 이미 설치된 타일인지 확인
        if (selectedNode.currentTurret != null)
        {
            CloseUI();
            return;
        }

        TowerData data =
            DataManager.instance.towerTable.Find(
                x => x.ID == towerIDList[index]
            );

        if (data == null)
            return;

        // 재화 확인
        if (!MoneyManager.instance.CanAfford(data.Place_Cost))
            return;

        Vector3 spawnPos = new Vector3(
            tileClickPosition.x,
            selectedNode.transform.position.y,
            tileClickPosition.z
        );

        // 타워 생성
        GameObject spawnedTurretObj =
            BuildManager.instance.SpawnSingleTurret(
                selectedNode,
                spawnPos,
                data.ID
            );

        // 설치 UI 닫기
        CloseUI();

        // 설치된 타워 상세 정보창
        if (spawnedTurretObj != null)
        {
            Turret spawnedTurret =
                spawnedTurretObj.GetComponent<Turret>();

            if (spawnedTurret != null)
            {
                spawnedTurret.Select();

                if (TowerInterface.Instance != null)
                {
                    TowerInterface.Instance.OpenUI(
                        spawnedTurret
                    );
                }
            }
            else
            {
                Debug.LogWarning(
                    "[TowerPlaceUI] Turret 컴포넌트가 없습니다."
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "[TowerPlaceUI] 타워 생성에 실패했습니다."
            );
        }
    }
}
