using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Stage 1 씬의 활성 빈 오브젝트에만 추가합니다. 완료 여부를 영구 저장하지 않습니다.
[DefaultExecutionOrder(-2000)]
[DisallowMultipleComponent]
public class Stage1TutorialController : MonoBehaviour
{
    public static Stage1TutorialController Instance { get; private set; }
    public enum Step { Welcome, Mission, ClickBase, PlaceTower, UpgradeTower, SellTower, RotateBase, Strategy, BeginBattle, Complete }

    [Header("게임 연결 (비우면 같은 씬에서 검색)")]
    public CenterTowerClick centerTower;
    public TowerRotator towerRotator;
    [Tooltip("점멸할 중앙 기지 모델. 비우면 CenterTowerClick 아래 모델을 사용합니다.")]
    public Transform highlightRoot;

    [Header("직접 배치한 UI 연결 (비우면 하위 오브젝트 이름으로 검색)")]
    public GameObject dialogueUI;
    public TMP_Text dialogueDesc;
    public TMP_Text characterName;
    public GameObject characterIcon;
    public GameObject missionUI;
    public TMP_Text missionDesc;
    public TMP_Text missionTitle;
    [Tooltip("선택 사항. 비워두면 대화창 배경 클릭으로 진행합니다.")]
    public Button dialogueNextButton;
    [Tooltip("선택 사항. 기존에 만든 안내 텍스트가 있을 때만 연결합니다.")]
    public TMP_Text continueHint;
    [Tooltip("QuantumTutorial 루트의 CanvasGroup. 비우면 해당 루트에 추가합니다.")]
    public CanvasGroup tutorialCanvasGroup;
    public Color completedColor = new Color(0.3f, 1f, 0.65f);

    [Header("대화 연출")]
    [Min(0f)] public float secondsPerCharacter = 0.025f;
    [Min(0f)] public float objectiveCompleteDelay = 0.7f;
    [Min(0f)] public float fadeDuration = 0.25f;

    [Header("기지 점멸")]
    public Color highlightColor = new Color(0.1f, 1f, 1f);
    [Min(0.1f)] public float blinkFrequency = 1.5f;

    [Header("튜토리얼 연습 재화")]
    [Tooltip("비용이 부족하면 필요한 만큼 보충합니다. 종료 시 시작 골드로 복구합니다.")]
    public bool supportPracticeMoney = true;

    [Header("Quantum 대사 (위에서부터 9단계)")]
    [TextArea(2, 4)]
    public string[] dialogueLines =
    {
        "퀀텀 브리치에 접속한 걸 환영합니다! 저는 안내를 맡은 Quantum이에요.",
        "저희의 임무는 다가오는 적으로부터 중앙 타워를 지키는 것입니다!",
        "중앙 기지를 클릭하면 타워를 설치할 수 있는 타일 4개가 나타납니다. 반짝이는 기지를 클릭해 보세요!",
        "타일 4개 중 하나를 클릭하고 원하는 1레벨 타워를 설치해 보세요!",
        "설치한 타워를 클릭하면 업그레이드할 수 있어요. 방금 설치한 타워를 한 번 업그레이드해 보세요!",
        "타워를 판매하면 골드를 돌려받을 수 있어요. 방금 업그레이드한 타워를 판매해 보세요!",
        "키보드 Q 또는 E를 누르면 기지를 회전할 수 있어요. 한 번 회전해 보세요!",
        "기지를 회전해 제한된 공간 안에서 타워를 효율적으로 배치하고 싸워봅시다!",
        "이제 다가오는 적들을 상대해 보죠. 준비됐다면 대화창을 클릭해 주세요!"
    };

    public bool IsRunning { get; private set; }
    public Step CurrentStep => step;
    private Step step;
    private bool ready;
    private bool objectivePending;
    private bool rotationRequested;
    private int enteredFrame;
    private int startingGold;
    private bool capturedGold;
    private Node practiceNode;
    private Turret practiceTurret;
    private CanvasGroup allUI;
    private RectTransform dialogueRect;
    private GameObject objectivePanel;
    private TMP_Text dialogueText;
    private TMP_Text objectiveText;
    private TMP_Text continueText;
    private Color textColor;
    private Button registeredDialogueButton;
    private Coroutine typingRoutine;
    private bool typing;
    private readonly List<HighlightState> highlights = new List<HighlightState>();
    private Bounds baseClickBounds;
    private bool hasBaseClickBounds;

    private class HighlightState
    {
        public Renderer renderer;
        public MaterialPropertyBlock original;
        public Material[] originals;
        public Material[] temporary;
    }

    public static bool IsStage1(Scene scene)
    {
        string key = scene.name.Replace(" ", "").Replace("_", "");
        return string.Equals(key, "Stage1", StringComparison.OrdinalIgnoreCase);
    }

    public static bool ShouldWaitForTutorial(Scene scene)
    {
        return Instance != null && Instance.isActiveAndEnabled &&
            Instance.IsRunning && Instance.gameObject.scene == scene;
    }

    private static bool ActiveFor(Component component)
    {
        return component != null && ShouldWaitForTutorial(component.gameObject.scene);
    }

    private bool CanAct(Step required)
    {
        return ready && !objectivePending && step == required &&
            Time.frameCount > enteredFrame + 1 && Time.timeScale > 0f && !GameEnded();
    }

    private bool GameEnded()
    {
        return GameManager.instance != null && GameManager.instance.isGameOver;
    }

    private void Awake()
    {
        if (!IsStage1(gameObject.scene)) { enabled = false; return; }
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        IsRunning = true;
    }

    private IEnumerator Start()
    {
        if (!IsRunning) yield break;
        if (centerTower == null) centerTower = FindInScene<CenterTowerClick>();
        if (towerRotator == null)
            towerRotator = centerTower != null && centerTower.towerRotator != null
                ? centerTower.towerRotator : FindInScene<TowerRotator>();
        if (centerTower == null || towerRotator == null)
        {
            Debug.LogError("[Tutorial] Center Tower와 Tower Rotator를 Inspector에 연결하세요. 웨이브는 준비될 때까지 대기합니다.", this);
            yield break;
        }

        if (!BindExistingUI()) yield break;
        float warningAt = Time.realtimeSinceStartup + 10f;
        while (MoneyManager.instance == null || !MoneyManager.instance.IsInitialized ||
               DataManager.instance == null || DataManager.instance.towerTable == null ||
               DataManager.instance.towerTable.Count == 0)
        {
            if (GameEnded()) yield break;
            if (Time.realtimeSinceStartup >= warningAt)
            {
                Debug.LogWarning("[Tutorial] MoneyManager와 타워 CSV 초기화를 기다리는 중입니다.", this);
                warningAt = Time.realtimeSinceStartup + 10f;
            }
            yield return null;
        }
        startingGold = MoneyManager.instance.currentGold;
        capturedGold = true;
        ready = true;
        SetStep(Step.Welcome);
        yield return FadeUI(1f);
    }

    private T FindInScene<T>() where T : Component
    {
        foreach (T item in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (item.gameObject.scene == gameObject.scene) return item;
        return null;
    }

    private void Update()
    {
        if (!IsRunning || !ready) return;
        if (GameEnded())
        {
            RestoreHighlight();
            if (allUI != null)
            {
                allUI.alpha = 0f;
                allUI.interactable = false;
                allUI.blocksRaycasts = false;
            }
            return;
        }
        if (step == Step.ClickBase && !objectivePending)
        {
            UpdateHighlight();
            // Collider가 자식에 있거나 클릭 컴포넌트와 분리된 모델에도 대응합니다.
            if (CanAct(Step.ClickBase) && Input.GetMouseButtonDown(0) && !PointerHitsUI())
            {
                Camera camera = Camera.main;
                if (camera != null && hasBaseClickBounds &&
                    baseClickBounds.IntersectRay(camera.ScreenPointToRay(Input.mousePosition)))
                    centerTower.OpenTilesForTutorial();
            }
        }
    }

    public static bool CanOpenBase(CenterTowerClick source)
    {
        if (!ActiveFor(source)) return true;
        var t = Instance;
        bool sameBase = source == t.centerTower ||
            (source.towerRotator != null && source.towerRotator == t.towerRotator);
        if (!sameBase || !t.ready || t.objectivePending ||
            Time.frameCount <= t.enteredFrame + 1 || Time.timeScale <= 0f || t.GameEnded()) return false;
        Canvas canvas = t.dialogueRect != null ? t.dialogueRect.GetComponentInParent<Canvas>() : null;
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (t.dialogueRect != null && RectTransformUtility.RectangleContainsScreenPoint(
                t.dialogueRect, Input.mousePosition, camera)) return false;
        return t.step == Step.ClickBase || t.step == Step.PlaceTower;
    }

    public static void NotifyBaseOpened(CenterTowerClick source)
    {
        if (ActiveFor(source) && Instance.CanAct(Step.ClickBase) &&
            (source == Instance.centerTower || source.towerRotator == Instance.towerRotator))
            Instance.CompleteObjective();
    }

    public static bool CanPlace(Node node, int towerID)
    {
        if (!ActiveFor(node)) return true;
        var t = Instance;
        if (!t.CanAct(Step.PlaceTower) || t.practiceTurret != null ||
            DataManager.instance == null || DataManager.instance.towerTable == null) return false;
        if (t.centerTower.towerTiles == null || !node.transform.IsChildOf(t.centerTower.towerTiles.transform))
            return false;
        TowerData data = DataManager.instance.towerTable.Find(x => x.ID == towerID);
        return data != null && data.Level == 1 && data.Upgrade_Cost > 0 &&
            DataManager.instance.towerTable.Exists(x => x.Tower_Name == data.Tower_Name && x.Level == 2);
    }

    public static void PreparePracticeMoney(int cost)
    {
        var t = Instance;
        if (t == null || !t.IsRunning || !t.ready || !t.supportPracticeMoney ||
            !t.capturedGold || MoneyManager.instance == null || cost <= 0) return;
        if (MoneyManager.instance.currentGold < cost)
            MoneyManager.instance.AddMoney(cost - MoneyManager.instance.currentGold);
    }

    public static void NotifyTowerPlaced(Node node, Turret turret)
    {
        if (!ActiveFor(node) || !Instance.CanAct(Step.PlaceTower)) return;
        Instance.practiceNode = node;
        Instance.practiceTurret = turret;
        Instance.CompleteObjective();
    }

    public static bool CanUpgrade(Turret turret)
    {
        return !ActiveFor(turret) || (Instance.CanAct(Step.UpgradeTower) && turret == Instance.practiceTurret);
    }

    public static bool UseSingleUpgradeForTutorial(Turret turret)
    {
        return ActiveFor(turret);
    }

    public static void NotifyTowerUpgraded(Node node, Turret upgradedTurret)
    {
        if (!ActiveFor(node) || !Instance.CanAct(Step.UpgradeTower) || node != Instance.practiceNode) return;
        Instance.practiceTurret = upgradedTurret;
        Instance.CompleteObjective();
    }

    public static bool CanSell(Turret turret)
    {
        return !ActiveFor(turret) || (Instance.CanAct(Step.SellTower) && turret == Instance.practiceTurret);
    }

    public static void NotifyTowerSold(Node node)
    {
        if (ActiveFor(node) && Instance.CanAct(Step.SellTower) && node == Instance.practiceNode)
        {
            Instance.practiceTurret = null;
            Instance.CompleteObjective();
        }
    }

    public static bool CanRotate(TowerRotator source)
    {
        if (!ActiveFor(source)) return true;
        return source == Instance.towerRotator && Instance.CanAct(Step.RotateBase) &&
            (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E));
    }

    public static void NotifyRotationStarted(TowerRotator source)
    {
        if (ActiveFor(source) && source == Instance.towerRotator && Instance.CanAct(Step.RotateBase))
            Instance.rotationRequested = true;
    }

    public static void NotifyRotationCompleted(TowerRotator source)
    {
        if (ActiveFor(source) && source == Instance.towerRotator &&
            Instance.rotationRequested && Instance.CanAct(Step.RotateBase))
            Instance.CompleteObjective();
    }

    private bool IsObjectiveStep()
    {
        return step >= Step.ClickBase && step <= Step.RotateBase;
    }

    private string ObjectiveLabel()
    {
        switch (step)
        {
            case Step.ClickBase: return "기지 클릭하기";
            case Step.PlaceTower: return "타워 설치하기";
            case Step.UpgradeTower: return "타워 업그레이드하기";
            case Step.SellTower: return "타워 판매하기";
            case Step.RotateBase: return "Q/E키로 기지 회전하기";
            default: return "";
        }
    }

    private void SetStep(Step next)
    {
        RestoreHighlight();
        step = next;
        enteredFrame = Time.frameCount;
        objectivePending = false;
        rotationRequested = false;
        if (step == Step.Complete) { StartCoroutine(FinishTutorial()); return; }
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        string line = dialogueLines != null && (int)step < dialogueLines.Length
            ? dialogueLines[(int)step] : "대화창을 클릭해 주세요.";
        typingRoutine = StartCoroutine(TypeLine(line));
        objectivePanel.SetActive(IsObjectiveStep());
        objectiveText.text = ObjectiveLabel() + "  0/1";
        objectiveText.color = textColor;
        if (continueText != null)
            continueText.text = IsObjectiveStep() ? "목표를 완료해 주세요" : "클릭하여 계속";
        if (step == Step.ClickBase) CacheHighlight();
        // 선택 UI가 잔액에 따라 버튼을 비활성화하는 경우에도 연습이 막히지 않게 선보충합니다.
        if (step == Step.PlaceTower && supportPracticeMoney)
        {
            int practiceCost = 0;
            foreach (TowerData data in DataManager.instance.towerTable)
                if (data.Level == 1 && data.Upgrade_Cost > 0 &&
                    DataManager.instance.towerTable.Exists(x => x.Tower_Name == data.Tower_Name && x.Level == 2))
                    practiceCost = Mathf.Max(practiceCost, data.Place_Cost);
            PreparePracticeMoney(practiceCost);
        }
        if (step == Step.UpgradeTower && practiceTurret != null)
        {
            TowerData data = DataManager.instance.towerTable.Find(x => x.ID == practiceTurret.towerID);
            if (data != null) PreparePracticeMoney(data.Upgrade_Cost);
        }
    }

    public void OnClickDialogue()
    {
        if (!ready || !IsRunning || step == Step.Complete || objectivePending || GameEnded() || Time.timeScale <= 0f) return;
        if (typing) { RevealLine(); return; }
        if (IsObjectiveStep()) return;
        SetStep((Step)((int)step + 1));
    }

    private IEnumerator TypeLine(string line)
    {
        typing = true;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.text = line;
        dialogueText.ForceMeshUpdate();
        int count = dialogueText.textInfo.characterCount;
        float shown = 0f;
        while (shown < count && secondsPerCharacter > 0f)
        {
            shown += Time.deltaTime / secondsPerCharacter;
            dialogueText.maxVisibleCharacters = Mathf.Min(count, Mathf.FloorToInt(shown));
            yield return null;
        }
        dialogueText.maxVisibleCharacters = int.MaxValue;
        typing = false;
        typingRoutine = null;
    }

    private void RevealLine()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = null;
        typing = false;
        dialogueText.maxVisibleCharacters = int.MaxValue;
    }

    private void CompleteObjective()
    {
        if (objectivePending) return;
        objectivePending = true;
        RestoreHighlight();
        RevealLine();
        objectiveText.text = ObjectiveLabel() + "  1/1";
        objectiveText.color = completedColor;
        StartCoroutine(AdvanceAfterObjective());
    }

    private IEnumerator AdvanceAfterObjective()
    {
        float remaining = Mathf.Max(0f, objectiveCompleteDelay);
        while (remaining > 0f)
        {
            if (GameEnded()) yield break;
            remaining -= Time.deltaTime;
            yield return null;
        }
        SetStep((Step)((int)step + 1));
    }

    private IEnumerator FinishTutorial()
    {
        RevealLine();
        centerTower.CloseTiles();
        if (TowerInterface.Instance != null) TowerInterface.Instance.CloseUI();
        if (supportPracticeMoney && capturedGold && MoneyManager.instance != null)
            MoneyManager.instance.currentGold = startingGold;
        towerRotator.ResetCooldownAfterTutorial();
        yield return FadeUI(0f);
        if (allUI != null)
        {
            allUI.alpha = 0f;
            allUI.interactable = false;
            allUI.blocksRaycasts = false;
        }
        IsRunning = false; // 이 시점부터 WaveManager가 첫 웨이브를 시작합니다.
        Debug.Log("[Tutorial] 완료: 연습 종료, Stage 1 웨이브 시작 허용", this);
    }

    private IEnumerator FadeUI(float target)
    {
        if (allUI == null) yield break;
        float start = allUI.alpha;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            allUI.alpha = Mathf.Lerp(start, target, elapsed / Mathf.Max(0.001f, fadeDuration));
            yield return null;
        }
        allUI.alpha = target;
    }

    private bool PointerHitsUI()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null) return false;
        var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
        { position = Input.mousePosition };
        var results = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, results);
        foreach (var result in results)
        {
            // PhysicsRaycaster가 반환한 월드 Collider는 UI 차단 대상이 아닙니다.
            if (!(result.module is GraphicRaycaster)) continue;
            Graphic graphic = result.gameObject.GetComponent<Graphic>();
            if (graphic != null && graphic.color.a <= 0.01f) continue;
            // 기존 프로젝트에서 클릭을 통과시키는 단순 Backdrop은 제외합니다.
            if (result.gameObject.transform.IsChildOf(transform) ||
                result.gameObject.GetComponentInParent<Selectable>() != null) return true;
        }
        return false;
    }

    private void CacheHighlight()
    {
        hasBaseClickBounds = false;
        Transform root = highlightRoot != null ? highlightRoot : towerRotator.transform;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))) continue;
            if (renderer.GetComponentInParent<Node>(true) != null ||
                renderer.GetComponentInParent<Turret>(true) != null) continue;
            if (!hasBaseClickBounds) { baseClickBounds = renderer.bounds; hasBaseClickBounds = true; }
            else baseClickBounds.Encapsulate(renderer.bounds);
            Material[] originals = renderer.sharedMaterials;
            Material[] copies = new Material[originals.Length];
            bool any = false;
            for (int i = 0; i < originals.Length; i++)
            {
                if (originals[i] == null) continue;
                copies[i] = new Material(originals[i]);
                copies[i].EnableKeyword("_EMISSION");
                any = true;
            }
            if (!any) continue;
            var item = new HighlightState
            {
                renderer = renderer,
                original = new MaterialPropertyBlock(),
                originals = originals,
                temporary = copies
            };
            renderer.GetPropertyBlock(item.original);
            // 기존 프로퍼티 블록의 색 덮어쓰기가 임시 머티리얼의 점멸을 가리지 않게 합니다.
            renderer.SetPropertyBlock(null);
            renderer.sharedMaterials = copies;
            highlights.Add(item);
        }
        if (!hasBaseClickBounds)
            Debug.LogError("[Tutorial] 중앙 기지 모델을 찾지 못했습니다. Highlight Root에 기지의 MeshRenderer가 포함된 모델 루트를 연결하세요.", this);
    }

    private void UpdateHighlight()
    {
        float pulse = (Mathf.Sin(Time.time * Mathf.PI * 2f * blinkFrequency) + 1f) * 0.5f;
        foreach (var item in highlights)
        {
            if (item.renderer == null) continue;
            for (int i = 0; i < item.temporary.Length; i++)
            {
                Material copy = item.temporary[i];
                Material original = item.originals[i];
                if (copy == null || original == null) continue;
                foreach (string property in new[] { "_BaseColor", "_Color", "_TintColor" })
                    if (copy.HasProperty(property))
                        copy.SetColor(property, Color.Lerp(original.GetColor(property), highlightColor, 0.25f + pulse * 0.65f));
                if (copy.HasProperty("_EmissionColor"))
                {
                    Color emission = original.GetColor("_EmissionColor");
                    copy.SetColor("_EmissionColor", emission + highlightColor * (0.5f + pulse * 3f));
                }
            }
        }
    }

    private void RestoreHighlight()
    {
        foreach (var item in highlights)
        {
            if (item.renderer != null)
            {
                item.renderer.sharedMaterials = item.originals;
                item.renderer.SetPropertyBlock(item.original);
            }
            if (item.temporary != null)
                foreach (Material material in item.temporary) if (material != null) Destroy(material);
        }
        highlights.Clear();
        hasBaseClickBounds = false;
    }

    private void OnDisable()
    {
        RestoreHighlight();
        if (allUI != null)
        {
            allUI.alpha = 0f;
            allUI.interactable = false;
            allUI.blocksRaycasts = false;
        }
        IsRunning = false;
    }

    private void OnDestroy()
    {
        RestoreHighlight();
        if (registeredDialogueButton != null)
            registeredDialogueButton.onClick.RemoveListener(OnClickDialogue);
        if (Instance == this) Instance = null;
    }

    private Transform FindUIChild(string childName)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            if (child != transform && child.name == childName) return child;
        return null;
    }

    private TMP_Text FindText(string childName)
    {
        Transform child = FindUIChild(childName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private bool BindExistingUI()
    {
        // 새 UI를 생성하지 않고 직접 배치한 기존 UI만 참조합니다.
        if (dialogueUI == null)
        {
            Transform found = FindUIChild("DialogueUI");
            if (found != null) dialogueUI = found.gameObject;
        }
        if (missionUI == null)
        {
            Transform found = FindUIChild("MissionUI");
            if (found != null) missionUI = found.gameObject;
        }
        if (characterIcon == null)
        {
            Transform found = FindUIChild("CharacterIcon");
            if (found != null) characterIcon = found.gameObject;
        }
        if (dialogueDesc == null) dialogueDesc = FindText("DialogueDesc");
        if (characterName == null) characterName = FindText("CharacterName");
        if (missionDesc == null) missionDesc = FindText("MissionDesc");
        if (missionTitle == null) missionTitle = FindText("MissionTitle");
        if (dialogueUI == null || dialogueDesc == null || missionUI == null || missionDesc == null)
        {
            Debug.LogError("[Tutorial] Dialogue UI, Dialogue Desc, Mission UI, Mission Desc를 연결하세요. 제공된 이름으로 QuantumTutorial 아래에 배치하면 자동 검색됩니다.", this);
            return false;
        }
        // 공통 페이드를 적용할 UI는 QuantumTutorial 아래에 있어야 합니다.
        if (!dialogueUI.transform.IsChildOf(transform) || !missionUI.transform.IsChildOf(transform) ||
            (characterIcon != null && !characterIcon.transform.IsChildOf(transform)))
        {
            Debug.LogError("[Tutorial] DialogueUI, MissionUI, CharacterIcon을 QuantumTutorial의 자식으로 배치하세요.", this);
            return false;
        }
        dialogueText = dialogueDesc;
        objectiveText = missionDesc;
        continueText = continueHint;
        objectivePanel = missionUI;
        dialogueRect = dialogueUI.GetComponent<RectTransform>();
        textColor = objectiveText.color;
        allUI = tutorialCanvasGroup;
        if (allUI == null) allUI = GetComponent<CanvasGroup>();
        if (allUI == null) allUI = gameObject.AddComponent<CanvasGroup>();
        if (allUI.gameObject != gameObject)
        {
            Debug.LogError("[Tutorial] Tutorial Canvas Group은 QuantumTutorial 루트의 CanvasGroup을 연결하세요.", this);
            return false;
        }
        tutorialCanvasGroup = allUI;
        allUI.alpha = 0f;
        allUI.interactable = true;
        allUI.blocksRaycasts = true;
        dialogueUI.SetActive(true);
        if (characterIcon != null) characterIcon.SetActive(true);
        // 이름과 미션 제목은 사용자가 작성한 텍스트를 유지합니다.
        dialogueText.raycastTarget = false;
        if (characterName != null) characterName.raycastTarget = false;
        if (continueText != null) continueText.raycastTarget = false;
        foreach (Graphic graphic in missionUI.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
        if (characterIcon != null)
            foreach (Graphic graphic in characterIcon.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

        Image background = dialogueUI.GetComponent<Image>();
        if (dialogueNextButton == null)
        {
            dialogueNextButton = dialogueUI.GetComponent<Button>();
            if (dialogueNextButton == null && background != null)
                dialogueNextButton = dialogueUI.AddComponent<Button>();
        }
        if (dialogueNextButton != null)
        {
            if (background != null && dialogueNextButton.gameObject == dialogueUI)
            {
                background.raycastTarget = true;
                dialogueNextButton.targetGraphic = background;
                dialogueNextButton.transition = Selectable.Transition.None;
            }
            dialogueNextButton.onClick.RemoveListener(OnClickDialogue);
            bool alreadyConnected = false;
            for (int i = 0; i < dialogueNextButton.onClick.GetPersistentEventCount(); i++)
                if (dialogueNextButton.onClick.GetPersistentTarget(i) == this &&
                    dialogueNextButton.onClick.GetPersistentMethodName(i) == nameof(OnClickDialogue))
                    alreadyConnected = true;
            if (!alreadyConnected)
            {
                dialogueNextButton.onClick.AddListener(OnClickDialogue);
                registeredDialogueButton = dialogueNextButton;
            }
        }
        else
        {
            Debug.LogError("[Tutorial] DialogueUI에 Image를 추가하거나 Dialogue Next Button을 연결하세요.", this);
            return false;
        }
        objectivePanel.SetActive(false);
        return true;
    }
}
