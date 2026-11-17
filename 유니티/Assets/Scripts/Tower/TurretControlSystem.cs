using UnityEngine;
using UnityEngine.EventSystems;

public class TurretControlSystem : MonoBehaviour
{
    public static TurretControlSystem instance;
    public static TurretControlSystem Instance => instance;

    public Turret selectedTurret;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        if (BuildManager.instance == null)
            return;

        if (GameManager.instance != null &&
            GameManager.instance.isGameOver)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            SellSelected();
            return;
        }

        if (!Input.GetKeyDown(BuildManager.instance.upgradeKey))
            return;

        // 선택한 타워 우선, 선택이 없으면 기존 마우스 조준 방식 사용
        if (selectedTurret == null)
            selectedTurret = FindTurretUnderMouse();

        if (selectedTurret == null)
            return;

        bool toFullLevel =
            Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl);

        if (toFullLevel)
            UpgradeToFullLevel();
        else
            UpgradeStepByStep();
    }

    private Turret FindTurretUnderMouse()
    {
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return null;
        }

        Camera camera = BuildManager.instance.mainCamera;

        if (camera == null)
            camera = Camera.main;

        if (camera == null)
            return null;

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
            return null;

        Turret turret = hit.collider.GetComponentInParent<Turret>();

        if (turret != null)
            return turret;

        Node node = hit.collider.GetComponentInParent<Node>();

        if (node == null || node.currentTurret == null)
            return null;

        return node.currentTurret.GetComponent<Turret>();
    }

    public void UpgradeStepByStep()
    {
        RequestUpgrade(false);
    }

    public void UpgradeToFullLevel()
    {
        RequestUpgrade(true);
    }

    private void RequestUpgrade(bool toFullLevel)
    {
        if (selectedTurret == null ||
            BuildManager.instance == null)
        {
            return;
        }

        BuildManager.instance.TryUpgradeTurret(
            selectedTurret.parentNode,
            selectedTurret,
            toFullLevel
        );
    }

    public void SellSelected()
    {
        if (selectedTurret == null ||
            BuildManager.instance == null)
        {
            return;
        }

        BuildManager.instance.SellTurret(
            selectedTurret.parentNode,
            selectedTurret
        );
    }
}