using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VFX_Stylized_Projectiles
{
    public class SpawnProjectile : MonoBehaviour
    {
        public GameObject firePoint;
        public List<GameObject> vfx = new List<GameObject>();
        public RotateToMouse rotateToMouse;

        private int currentIndex = 0;
        private GameObject effectToSpawn;
        private float timeToFire = 0;

        void Start()
        {
            if (vfx.Count > 0)
                effectToSpawn = vfx[currentIndex];
        }

        void Update()
        {
            HandleScrollInput();

            if (Input.GetMouseButton(0) && Time.time >= timeToFire)
            {
                timeToFire = Time.time + 1 / effectToSpawn.GetComponent<ProjectileMove>().fireRate;
                SpawnVFX();
            }
        }

        void HandleScrollInput()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");

            if (scroll > 0f)
            {
                currentIndex++;
                if (currentIndex >= vfx.Count) currentIndex = 0;
                effectToSpawn = vfx[currentIndex];
                Debug.Log("Switched to VFX: " + effectToSpawn.name);
            }
            else if (scroll < 0f)
            {
                currentIndex--;
                if (currentIndex < 0) currentIndex = vfx.Count - 1;
                effectToSpawn = vfx[currentIndex];
                Debug.Log("Switched to VFX: " + effectToSpawn.name);
            }
        }

        void SpawnVFX()
        {
            if (firePoint != null && effectToSpawn != null)
            {
                GameObject spawned = Instantiate(effectToSpawn, firePoint.transform.position, Quaternion.identity);
                if (rotateToMouse != null)
                {
                    spawned.transform.localRotation = rotateToMouse.GetRotation();
                }
            }
            else
            {
                Debug.LogWarning("Missing fire point or effect.");
            }
        }
    }
}