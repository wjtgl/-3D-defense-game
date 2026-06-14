using UnityEngine;

public class SimpleNeonDeath : MonoBehaviour
{
	public ParticleSystem deathEffect; // 만든 파티클 시스템 연결

	public void OnDeath()
	{
		// 1. 파티클을 적 위치에서 떼어내기 (적은 사라져도 파티클은 남아야 하므로)
		deathEffect.transform.parent = null;

		// 2. 파티클 실행
		deathEffect.Play();

		// 3. 파티클 오브젝트는 3초 뒤에 삭제
		Destroy(deathEffect.gameObject, 3f);

		// 4. 적 본체 삭제
		Destroy(gameObject);
	}

	/*
	// 테스트용: 스페이스바 누르면 사망 효과 확인
	void Update()
	{
		if (Input.GetKeyDown(KeyCode.Space)) OnDeath();
	}
	*/
}