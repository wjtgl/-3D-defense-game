using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// 일반 EnemyAnimation과 별도로 LOCKBIT 애니메이션을 관리합니다.
[RequireComponent(typeof(Enemy))]
public class BossAnimation : MonoBehaviour
{
    [Header("보스 Animator")]
    [SerializeField] private Animator animator;

    [Header("이동 감지")]
    [SerializeField, Min(0f)] private float walkThreshold = 0.1f;

    [Header("애니메이션 재생 시간 (실제 클립 길이에 맞춰 수정)")]
    [Min(0f)] public float roarDuration = 3f;
    [Min(0f)] public float attackDuration = 1.5f;
    [Min(0f)] public float skillDuration = 2.5f;
    [Min(0f)] public float phase2Duration = 3f;

    [Header("디버그")]
    public bool showDebugLog = true;

    private NavMeshAgent agent;
    private Enemy enemy;
    private Coroutine actionRoutine;
    private bool isActionPlaying;
    private bool isDead;

    private static readonly int Walking = Animator.StringToHash("IsWalking");
    private static readonly int Attack = Animator.StringToHash("Attack");
    private static readonly int Roar = Animator.StringToHash("Roar");
    private static readonly int Skill = Animator.StringToHash("Skill");
    private static readonly int Phase2 = Animator.StringToHash("Phase2");
    private static readonly int Die = Animator.StringToHash("Die");

    public bool IsDead => isDead;
    public bool IsPlayingAction => isActionPlaying;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemy = GetComponent<Enemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Debug.LogError($"[BossAnimation] Animator 없음: {name}", this);
            return;
        }
        animator.applyRootMotion = false;
        SetWalking(false);
    }

    private void Update()
    {
        if (isDead) return;
        if (enemy != null && enemy.IsDeadCheck()) { PlayDie(); return; }
        if (animator == null || isActionPlaying) return;

        bool moving = agent != null && agent.enabled && agent.isOnNavMesh &&
                      !agent.isStopped && agent.velocity.sqrMagnitude > walkThreshold * walkThreshold;
        SetWalking(moving);
    }

    private bool HasParameter(int hash, AnimatorControllerParameterType type)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter param in animator.parameters)
            if (param.nameHash == hash && param.type == type) return true;
        return false;
    }

    private void SetWalking(bool value)
    {
        if (HasParameter(Walking, AnimatorControllerParameterType.Bool))
            animator.SetBool(Walking, value);
    }

    private void FireTrigger(int hash, string label)
    {
        if (animator == null) return;
        if (!HasParameter(hash, AnimatorControllerParameterType.Trigger))
        {
            Debug.LogWarning($"[BossAnimation] Animator에 {label} Trigger가 없습니다.", this);
            return;
        }
        foreach (AnimatorControllerParameter param in animator.parameters)
            if (param.type == AnimatorControllerParameterType.Trigger)
                animator.ResetTrigger(param.nameHash);
        animator.SetTrigger(hash);
    }

    private void PlayAction(int hash, string label, float duration)
    {
        if (isDead || animator == null) return;
        if (actionRoutine != null) StopCoroutine(actionRoutine);
        isActionPlaying = true;
        SetWalking(false);
        FireTrigger(hash, label);
        if (showDebugLog) Debug.Log($"[BossAnimation] {name}: {label}", this);
        actionRoutine = StartCoroutine(ActionWait(duration));
    }

    private IEnumerator ActionWait(float duration)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, duration));
        isActionPlaying = false;
        actionRoutine = null;
    }

    public void PlayRoar() => PlayAction(Roar, "Roar", roarDuration);
    public void PlayAttack() => PlayAction(Attack, "Attack", attackDuration);
    public void PlaySkill() => PlayAction(Skill, "Skill", skillDuration);
    public void PlayPhase2() => PlayAction(Phase2, "Phase2", phase2Duration);

    public void PlayDie()
    {
        if (isDead) return;
        isDead = true;
        isActionPlaying = false;
        if (actionRoutine != null) StopCoroutine(actionRoutine);
        actionRoutine = null;
        SetWalking(false);
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        FireTrigger(Die, "Die");
        if (showDebugLog) Debug.Log($"[BossAnimation] 보스 사망: {name}", this);
    }

    public void ResetAnimation()
    {
        if (actionRoutine != null) StopCoroutine(actionRoutine);
        actionRoutine = null;
        isDead = false;
        isActionPlaying = false;
        if (animator != null)
            foreach (AnimatorControllerParameter param in animator.parameters)
                if (param.type == AnimatorControllerParameterType.Trigger)
                    animator.ResetTrigger(param.nameHash);
        SetWalking(false);
    }
}
