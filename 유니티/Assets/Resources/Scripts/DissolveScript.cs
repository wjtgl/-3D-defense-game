using UnityEngine;
using System.Collections;

public class DissolveScript : MonoBehaviour
{
    [Header("연결 설정")]
    // 적에게 연결할 파티클 시스템 (인스펙터에서 드래그 연결)
    public ParticleSystem binaryEffect;

    [Header("수치 설정")]
    // 페이드 아웃 속도 (숫자 클수록 빠르게 사라짐)
    public float fadeSpeed = 0.8f;

    // true면 사망 시 오브젝트 크기도 같이 줄어듦
    public bool shrinkScale = true;

    [Header("파티클 설정")]
    // 파티클 최대 개수 (1~1000 사이 슬라이더로 조절)
    [Range(1, 1000)]
    public int maxParticles = 100;

    // 오브젝트의 Renderer 컴포넌트 (색상 제어용)
    private Renderer rend;

    // 현재 머티리얼 색상 저장용
    private Color matColor;

    // 이미 사망 처리 중인지 체크 (중복 호출 방지)
    private bool isDead = false;

    void Start()
    {
        // Renderer 컴포넌트 가져오기
        rend = GetComponent<Renderer>();

        // Renderer가 있으면 현재 색상 저장
        if (rend != null)
            matColor = rend.material.color;

        // 파티클 최대 개수 적용 후 정지 상태로 대기
        if (binaryEffect != null)
        {
            var main = binaryEffect.main;
            main.maxParticles = maxParticles;
            binaryEffect.Stop();
        }
    }

    // 외부(적 HP 스크립트 등)에서 사망 시 이 함수를 호출
    public void StartDeath()
    {
        isDead = true;
        StartCoroutine(FadeOutAndDestroy());
    }

    IEnumerator FadeOutAndDestroy()
    {
        if (binaryEffect != null)
        {
            // 파티클 개수 재확인 후 적용
            var main = binaryEffect.main;
            main.maxParticles = maxParticles;

            // 부모(적 오브젝트)에서 분리 → 적이 삭제돼도 파티클은 공중에 남음
            binaryEffect.transform.parent = null;
            binaryEffect.Play();
        }

        float alpha = 1.0f; // 투명도 시작값 (1 = 완전 불투명)
        Vector3 initialScale = transform.localScale; // 원래 크기 저장

        // alpha가 0이 될 때까지 매 프레임 반복
        while (alpha > 0)
        {
            // fadeSpeed에 따라 alpha 감소
            alpha -= Time.deltaTime * fadeSpeed;

            // 머티리얼 투명도 적용
            if (rend != null)
            {
                matColor.a = Mathf.Max(0, alpha); // 0 미만으로 안 내려가게 clamp
                rend.material.color = matColor;
            }

            // shrinkScale이 true면 크기도 alpha 비율로 줄임
            if (shrinkScale)
                transform.localScale = initialScale * alpha;

            yield return null; // 다음 프레임까지 대기
        }

        // 적 본체 삭제
        Destroy(gameObject);

        // 파티클 오브젝트는 2초 뒤 삭제 (이펙트 재생 시간 확보)
        if (binaryEffect != null)
            Destroy(binaryEffect.gameObject, 2.0f);
    }
}