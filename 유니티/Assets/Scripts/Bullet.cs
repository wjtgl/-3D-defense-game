using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 50f;
    public int damage = 20;
    public float lifeTime = 3f; // 사거리 밖으로 나갈 경우를 대비한 자동 삭제 시간

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // 생성된 시점의 Forward(정면) 방향으로 계속 이동
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
            }
            Destroy(gameObject); // 적중 시 제거
        }
    }
}
