using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// 타워 설치 UI 팝업을 관리하는 스크립트
/// </summary>
public class TowerPlaceUI : MonoBehaviour
{
    public static TowerPlaceUI Instance;

    [Header("UI 패널 (팝업 전체)")]
    public GameObject uiPanel;
    public Button backdropButton; // 바깥 클릭 감지용 투명 버튼

    [Header("타워 슬롯 버튼 배열")]
    public Button[] towerButtons;
    public Image[] towerIcons;
    public TextMeshProUGUI[] towerNameTexts;
    public TextMeshProUGUI[] towerCostTexts;

    [Header("설치할 타워 ID 목록")]
    public int[] towerIDList;

    [Header("설치될 타워 크기")]
    public float towerScale = 1f;

    public bool IsUIOpen { get; private set; }

    private Node selectedNode;
    private Vector3 tileClickPosition;
    private CenterTowerClick centerTowerClick;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoRebind();
    }

    public void AutoRebind()
    {
        Instance = this;
        CloseUI();

        if (uiPanel == null)
        {
            GameObject panel = GameObject.Find("TowerPlaceUI_Panel") ?? GameObject.Find("TowerPlacePanel");
            if (panel != null) uiPanel = panel;
        }

        if (uiPanel != null && uiPanel.activeSelf)
            uiPanel.SetActive(false);

        centerTowerClick = FindFirstObjectByType<CenterTowerClick>();

        if (backdropButton != null)
        {
            backdropButton.interactable = false;
            backdropButton.onClick.RemoveAllListeners();
            backdropButton.onClick.AddListener(CloseUI);
        }

        for (int i = 0; i < towerButtons.Length; i++)
        {
            int capturedIndex = i;
            if (towerButtons[capturedIndex] != null)
            {
                towerButtons[capturedIndex].onClick.RemoveAllListeners();
                towerButtons[capturedIndex].onClick.AddListener(() => OnTowerSelected(capturedIndex));
            }
        }
    }

    void Start()
    {
        AutoRebind();
    }

    public void OpenUI(Node node)
    {
        if (node == null || uiPanel == null) return;

        selectedNode = node;
        IsUIOpen = true;

        if (Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                tileClickPosition = new Vector3(hit.point.x, node.transform.position.y, hit.point.z);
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

        uiPanel.SetActive(true);
        RefreshUI();

        if (backdropButton != null)
        {
            backdropButton.interactable = false;
            StartCoroutine(EnableBackdropNextFrame());
        }
    }

    IEnumerator EnableBackdropNextFrame()
    {
        yield return new WaitUntil(() => Input.GetMouseButtonUp(0));
        yield return null;

        if (this != null && backdropButton != null)
            backdropButton.interactable = true;
    }

    public void CloseUI()
    {
        if (uiPanel != null)
            uiPanel.SetActive(false);

        IsUIOpen = false;
        selectedNode = null;

        if (backdropButton != null)
            backdropButton.interactable = false;

        if (centerTowerClick != null)
            centerTowerClick.CloseTiles();
    }

    void RefreshUI()
    {
        if (DataManager.instance == null || DataManager.instance.towerTable == null || MoneyManager.instance == null)
            return;

        for (int i = 0; i < towerButtons.Length; i++)
        {
            if (towerButtons[i] == null) continue;

            if (i >= towerIDList.Length)
            {
                towerButtons[i].interactable = false;
                continue;
            }

            TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerIDList[i]);
            if (data == null)
            {
                towerButtons[i].interactable = false;
                continue;
            }

            if (towerNameTexts.Length > i && towerNameTexts[i] != null)
                towerNameTexts[i].text = data.Tower_Name;

            if (towerCostTexts.Length > i && towerCostTexts[i] != null)
                towerCostTexts[i].text = $"{data.Place_Cost}";

            towerButtons[i].interactable = MoneyManager.instance.CanAfford(data.Place_Cost);
        }
    }

    void OnTowerSelected(int index)
    {
        if (selectedNode == null || DataManager.instance == null || MoneyManager.instance == null || BuildManager.instance == null)
        {
            CloseUI();
            return;
        }

        if (index < 0 || index >= towerIDList.Length) return;

        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerIDList[index]);
        if (data == null) return;

        if (!MoneyManager.instance.CanAfford(data.Place_Cost)) return;

        if (selectedNode.currentTurret != null) return;

        Vector3 spawnPos = new Vector3(tileClickPosition.x, selectedNode.transform.position.y, tileClickPosition.z);

        // 1. 타워 스폰
        GameObject spawnedTurretObj = BuildManager.instance.SpawnSingleTurret(selectedNode, spawnPos, data.ID);

        // 2. 설치 UI 먼저 닫기 (팝업 꼬임 방지)
        CloseUI();

        // ★ 3. 첫 소환(설치) 직후 곧바로 해당 타워의 상세 정보창(TowerInterface)을 띄움
        if (spawnedTurretObj != null)
        {
            Turret spawnedTurret = spawnedTurretObj.GetComponent<Turret>();
            if (spawnedTurret != null)
            {
                spawnedTurret.Select(); // 타워 선택 상태 활성화
                if (TowerInterface.Instance != null)
                {
                    TowerInterface.Instance.OpenUI(spawnedTurret); // 정보창 오픈
                }
            }
        }
    }
}