using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Enemy))]
public class BossUIBinder : MonoBehaviour
{
    [Header("초기화 대기")]
    [SerializeField, Min(0.1f)]
    private float initializationTimeout = 5f;

    private Enemy enemy;
    private BossUIController connectedUI;
    private Coroutine bindingRoutine;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
    }

    private void OnEnable()
    {
        bindingRoutine = StartCoroutine(BindWhenReady());
    }

    private IEnumerator BindWhenReady()
    {
        // 생성 직후 Awake와 Enemy.Start의 초기화를 기다림
        yield return null;

        string sceneName = gameObject.scene.name;

        bool isStage2 =
            sceneName.Contains("Stage 2") ||
            sceneName.Contains("Stage2");

        bool isStage3 =
            sceneName.Contains("Stage 3") ||
            sceneName.Contains("Stage3");

        float elapsed = 0f;
        string failureReason = "초기화 대기";
        BossUIController ui = null;

        while (elapsed < initializationTimeout)
        {
            if (enemy == null)
            {
                failureReason = "Enemy 컴포넌트가 없어졌습니다.";
                break;
            }

            GameManager gm = GameManager.instance;

            if (gm != null && gm.isGameOver)
            {
                bindingRoutine = null;
                yield break;
            }

            // ID가 아직 초기화되지 않았으면 계속 기다림
            if (enemy.enemyID != 0)
            {
                bool targetMallox =
                    isStage2 && enemy.enemyID == 20051;

                bool targetLockbit =
                    isStage3 && enemy.enemyID == 20052;

                // Stage 3 MALLOX는 UI 연결 대상에서 제외
                if (!targetMallox && !targetLockbit)
                {
                    Debug.Log(
                        $"[BossUIBinder] UI 표시 제외: " +
                        $"Scene={sceneName}, ID={enemy.enemyID}",
                        this
                    );

                    bindingRoutine = null;
                    yield break;
                }

                if (gm == null)
                {
                    failureReason = "GameManager가 없습니다.";
                }
                else if (
                    gm.currentStageID != (isStage2 ? 40001 : 40002))
                {
                    failureReason =
                        $"스테이지 초기화 대기: " +
                        $"currentStageID={gm.currentStageID}";
                }
                else if (targetMallox && gm.currentWaveIndex != 9)
                {
                    failureReason =
                        $"Stage 2 MALLOX 표시 조건은 9웨이브입니다. " +
                        $"현재={gm.currentWaveIndex}";
                }
                else if (enemy.maxHealth <= 0f ||
                         enemy.health <= 0f)
                {
                    failureReason =
                        $"체력 초기화 대기: " +
                        $"{enemy.health}/{enemy.maxHealth}";
                }
                else if (enemy.IsDeadCheck())
                {
                    failureReason = "Enemy가 사망 상태입니다.";
                    break;
                }
                else
                {
                    if (ui == null)
                        ui = FindUIInSameScene();

                    if (ui == null)
                    {
                        failureReason =
                            "같은 씬에 BossUIController가 없습니다.";
                    }
                    else
                    {
                        if (!ui.gameObject.activeSelf)
                            ui.gameObject.SetActive(true);

                        if (!ui.enabled)
                            ui.enabled = true;

                        if (!ui.gameObject.activeInHierarchy)
                        {
                            failureReason =
                                "BossUI의 부모 오브젝트 또는 " +
                                "Canvas가 비활성화되어 있습니다.";
                        }
                        else if (ui.TryShowBoss(enemy))
                        {
                            connectedUI = ui;

                            Debug.Log(
                                $"[BossUIBinder] 연결 성공: " +
                                $"Scene={sceneName}, " +
                                $"ID={enemy.enemyID}, " +
                                $"HP={enemy.health}/{enemy.maxHealth}",
                                this
                            );

                            bindingRoutine = null;
                            yield break;
                        }
                        else
                        {
                            failureReason =
                                "TryShowBoss가 연결을 거절했습니다. " +
                                "Controller의 표시 조건 또는 " +
                                "기존 보스 연결 상태를 확인하세요.";
                        }
                    }
                }
            }
            else
            {
                failureReason = "Enemy ID가 아직 0입니다.";
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Debug.LogError(
            $"[BossUIBinder] 연결 실패: {gameObject.name}\n" +
            $"Scene={sceneName}, " +
            $"ID={(enemy != null ? enemy.enemyID : -1)}\n" +
            $"원인: {failureReason}",
            this
        );

        bindingRoutine = null;
    }

    private BossUIController FindUIInSameScene()
    {
        BossUIController[] controllers =
            FindObjectsByType<BossUIController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (BossUIController controller in controllers)
        {
            if (controller != null &&
                controller.gameObject.scene == gameObject.scene)
            {
                return controller;
            }
        }

        return null;
    }

    private void OnDisable()
    {
        if (bindingRoutine != null)
        {
            StopCoroutine(bindingRoutine);
            bindingRoutine = null;
        }

        if (connectedUI != null)
            connectedUI.ReleaseBoss(enemy);

        connectedUI = null;
    }
}