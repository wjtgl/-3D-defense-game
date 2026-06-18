using UnityEngine;

public class SimpleNeonDeath : MonoBehaviour
{
    // 사망 시 재생할 파티클 시스템 (인스펙터에서 드래그 연결)
    public ParticleSystem deathEffect;

    [Header("파티클 설정")]
    // 파티클 최대 개수 (1~1000 사이 슬라이더로 조절)
    [Range(1, 1000)]
    public int maxParticles = 100;

    // 외부(적 HP 스크립트 등)에서 사망 시 이 함수를 호출
    public void OnDeath()
    {
        if (deathEffect != null)
        {
            // 파티클 최대 개수 적용
            var main = deathEffect.main;
            main.maxParticles = maxParticles;

            // 부모(적 오브젝트)에서 분리 → 적이 삭제돼도 파티클은 공중에 남음
            deathEffect.transform.parent = null;

            // 파티클 재생
            deathEffect.Play();

            // 파티클 오브젝트는 3초 뒤 삭제 (이펙트 재생 시간 확보)
            Destroy(deathEffect.gameObject, 3f);
        }

        // 적 본체 삭제
        Destroy(gameObject);
    }
}