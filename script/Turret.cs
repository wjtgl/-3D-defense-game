using Unity.Android.Gradle;
using UnityEditor.Rendering;
using UnityEngine;

public class Turret : MonoBehaviour
{
    public float range = 10f;
    public float fireRate = 1f;
    private float fireCountdown = 0f;

    public GameObject bulletPrefab;
    public Transform firePoint;
    private Transform target;
    

    // Update is called once per frame
    void Update()
    {
        updateTarget();

        if (target == null) return;

        //ÀûÀ» ¹Ù¶óº¸´Â ·ÎÁ÷
        Vector3 dir = transform.position - transform.position;
        Quaternion lookRotation = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Euler(0f, lookRotation.eulerAngles.y, 0f);

        if(fireCountdown<=0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }
        fireCountdown -= Time.deltaTime;
    }

    void updateTarget()
    {
        GameObject[] enemies=GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distanceToEnemy = Vector3.Distance(transform.position, enemy.transform.position);
            if(distanceToEnemy<shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy;
            }
        }
        if (nearestEnemy != null && shortestDistance <= range)
        {
            target = nearestEnemy.transform;
        }
        else
            target = null;
    }

    void Shoot()
    {
        GameObject bulletGo = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        //Bullet bullet = bulletGO.GetComponent<Bullet>(); //ÃÑ¾ËÇÁ¸®ÆÕ
        //if (bullet != null) bullet.Seek(target); //ÃÑ¾ËÇÁ¸®ÆÕ
    }
}
