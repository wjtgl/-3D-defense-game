using UnityEngine;

public class Bullet : MonoBehaviour
{
    private Transform target;
    private Vector3 targetLastPos;
    private float damage;
    private bool isArc;

    [Header("비행 및 폭발 설정")]
    public float speed = 50f;
    public float explosionRadius = 5f;
    public float arcHeight = 5.0f;
    private float progress = 0f;
    private Vector3 startPos;

    public void Seek(Transform _target, float _damage, bool _isArc)
    {
        target = _target;
        damage = _damage;
        isArc = _isArc;
        startPos = transform.position;
        progress = 0f;
        if (target != null) targetLastPos = target.position;
    }

    void Update()
    {
        if (target != null) targetLastPos = target.position;

        if (isArc) // 포물선 비행 (3레벨용)
        {
            float distance = Vector3.Distance(startPos, targetLastPos);
            if (distance <= 0.1f) progress = 1.0f;
            else progress += Time.deltaTime * (speed / distance);

            if (progress >= 1.0f) { HitTarget(); return; }

            Vector3 currentPos = Vector3.Lerp(startPos, targetLastPos, progress);
            currentPos.y += Mathf.Sin(progress * Mathf.PI) * arcHeight;

            Vector3 moveDir = currentPos - transform.position;
            if (moveDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(moveDir);
            transform.position = currentPos;
        }
        else // 직선 비행 (1, 2레벨용)
        {
            Vector3 dir = targetLastPos - transform.position;
            float distThisFrame = speed * Time.deltaTime;
            if (dir.magnitude <= distThisFrame) { HitTarget(); return; }
            transform.Translate(dir.normalized * distThisFrame, Space.World);
            transform.LookAt(targetLastPos);
        }
    }

    void HitTarget()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
        foreach (Collider col in colliders)
        {
            if (col.CompareTag("Enemy")) col.GetComponent<Enemy>()?.TakeDamage(damage);
        }
        Destroy(gameObject);
    }
}