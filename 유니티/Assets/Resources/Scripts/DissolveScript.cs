using UnityEngine;
using System.Collections;

public class DissolveScript : MonoBehaviour
{
    [Header("연결 설정")]
    public ParticleSystem binaryEffect;

    [Header("수치 설정")]
    public float fadeSpeed = 0.8f;
    public bool shrinkScale = true;

    private Renderer rend;
    private Color matColor;
    private bool isDead = false;

    void Start()
    {
        rend = GetComponent<Renderer>();
        if (rend != null)
            matColor = rend.material.color;

        if (binaryEffect != null)
            binaryEffect.Stop();
    }

    /*
    void Update()
    {
        // 테스트용: K키로 사망 이펙트 확인 (Die()에서 직접 호출하므로 미사용)
    
        if (Input.GetKeyDown(KeyCode.K) && !isDead)
        StartDeath();
    }
    */

    public void StartDeath()
    {
        isDead = true;
        StartCoroutine(FadeOutAndDestroy());
    }

    IEnumerator FadeOutAndDestroy()
    {
        if (binaryEffect != null)
        {
            // 부모 자식 관계를 끊어야 적이 사라져도 파티클이 공중에 남습니다.
            binaryEffect.transform.parent = null;
            binaryEffect.Play();
        }

        float alpha = 1.0f;
        Vector3 initialScale = transform.localScale;

        while (alpha > 0)
        {
            alpha -= Time.deltaTime * fadeSpeed;

            if (rend != null)
            {
                matColor.a = Mathf.Max(0, alpha);
                rend.material.color = matColor;
            }

            if (shrinkScale)
                transform.localScale = initialScale * alpha;

            yield return null;
        }

        Destroy(gameObject);

        if (binaryEffect != null)
            Destroy(binaryEffect.gameObject, 2.0f);
    }
}