using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;

namespace VFX_Stylized_Projectiles
{
    public class ProjectileMove : MonoBehaviour
    {
        public float speed;
        public float fireRate;
        public GameObject Muzzle;
        public GameObject Hit;

        void Start()
        {
            if (Muzzle != null)
            {
                var muzzleVFX = Instantiate(Muzzle, transform.position, Quaternion.identity);
                muzzleVFX.transform.forward = gameObject.transform.forward;
                var psMuzzle = muzzleVFX.GetComponent<ParticleSystem>();
                if (psMuzzle != null)
                    Destroy(muzzleVFX, psMuzzle.main.duration);
                else
                {
                    var psChild = muzzleVFX.transform.GetChild(0).GetComponent<ParticleSystem>();
                    Destroy(muzzleVFX, psChild.main.duration);
                }
            }
        }


        void Update()
        {
            if (speed != 0)
            {
                transform.position += transform.forward * (speed * Time.deltaTime);
                var psChild = gameObject.transform.GetChild(0).GetComponent<ParticleSystem>();
                Destroy(gameObject, psChild.main.duration);
            }


        }

        void OnCollisionEnter(Collision co)
        {
            speed = 0;

            ContactPoint contact = co.contacts[0];
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, contact.normal);
            Vector3 pos = contact.point;

            var psProjectile = gameObject.GetComponent<ParticleSystem>();

            if (psProjectile != null)
                Destroy(gameObject, psProjectile.main.duration);
            else
            {
                var psChild = gameObject.transform.GetChild(0).GetComponent<ParticleSystem>();
                Destroy(gameObject, psChild.main.duration);
            }

            if (Hit != null)
            {
                var hitVFX = Instantiate(Hit, pos, rot);
                var psHit = hitVFX.GetComponent<ParticleSystem>();
                if (psHit != null)
                    Destroy(hitVFX, psHit.main.duration);
                else
                {
                    var psChild = hitVFX.transform.GetChild(0).GetComponent<ParticleSystem>();
                    Destroy(hitVFX, psChild.main.duration);
                }
            }




        }
    }
}