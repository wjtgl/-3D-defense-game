using UnityEngine;
using UnityEngine.AI;

public class EnemyAnimation : MonoBehaviour
{
    [Header("애니메이터")]
    [SerializeField] private Animator animator;

    [Header("이동 애니메이션")]
    [SerializeField] private float walkThreshold = 0.1f;

    private NavMeshAgent agent;
    private Enemy enemy;

    private bool isAttacking;
    private bool isDead;

    private static readonly int WalkHash =
        Animator.StringToHash("IsWalking");

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private static readonly int DieHash =
        Animator.StringToHash("Die");

    public bool IsAttacking => isAttacking;
    public bool IsDead => isDead;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemy = GetComponent<Enemy>();

        if (animator == null)
        {
            animator =
                GetComponentInChildren<Animator>(true);
        }

        if (animator == null)
        {
            Debug.LogWarning(
                $"[EnemyAnimation] Animator 없음: {name}",
                this
            );
            return;
        }

        animator.applyRootMotion = false;

        animator.SetBool(WalkHash, false);
    }

    private void Update()
    {
        if (animator == null)
            return;

        if (isDead || isAttacking)
            return;

        if (enemy != null && enemy.IsDeadCheck())
        {
            PlayDie();
            return;
        }

        bool moving = false;

        if (agent != null &&
            agent.enabled &&
            agent.isOnNavMesh &&
            !agent.isStopped)
        {
            moving =
                agent.velocity.sqrMagnitude >
                walkThreshold * walkThreshold;
        }

        animator.SetBool(WalkHash, moving);
    }

    public void PlayIdle()
    {
        if (animator == null || isDead)
            return;

        if (isAttacking)
            return;

        animator.SetBool(WalkHash, false);
    }

    public void PlayWalk()
    {
        if (animator == null ||
            isDead ||
            isAttacking)
        {
            return;
        }

        animator.SetBool(WalkHash, true);
    }

    public void PlayAttack()
    {
        if (isDead || isAttacking)
            return;

        isAttacking = true;

        if (animator == null)
            return;

        animator.SetBool(WalkHash, false);

        animator.ResetTrigger(DieHash);
        animator.ResetTrigger(AttackHash);
        animator.SetTrigger(AttackHash);
    }

    public void PlayDie()
    {
        if (isDead)
            return;

        isDead = true;
        isAttacking = false;

        if (animator == null)
            return;

        animator.SetBool(WalkHash, false);

        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(DieHash);
        animator.SetTrigger(DieHash);
    }

    public void ResetAnimation()
    {
        isDead = false;
        isAttacking = false;

        if (animator == null)
            return;

        animator.ResetTrigger(AttackHash);
        animator.ResetTrigger(DieHash);
        animator.SetBool(WalkHash, false);
    }
}
