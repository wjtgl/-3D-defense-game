using UnityEngine;

public class ShieldController : MonoBehaviour
{
    private const int MAX_HITS = 6;
    private Material shieldMaterial;

    // 셰이더 프로퍼티 ID 캐싱 (성능 최적화)
    private static readonly int HitPosId = Shader.PropertyToID("_HitPos");
    private static readonly int HitTimeId = Shader.PropertyToID("_HitTime");

    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[] hitTimes = new float[MAX_HITS];

    void Start()
    {
        // 오브젝트의 렌더러에서 머티리얼 가져오기
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            shieldMaterial = renderer.material;
        }
        else
        {
            Debug.LogError("오브젝트에 Renderer 컴포넌트가 없습니다!");
        }

        // 초기화: 모든 충돌 위치를 일단 구체 중심(0,0,0)으로 설정
        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0f, 0f, 0f, 1f);
        }
    }

    void Update()
    {
        if (shieldMaterial == null) return;

        // [상시 활성화 테스트] 
        // 유니티 내장 시간인 Time.time을 매 프레임 모든 피격 시간에 주입합니다.
        // 이렇게 하면 셰이더 내부의 elapsed(경과 시간)가 항상 0이 되어 피격 효과가 영구적으로 켜집니다.
        float currentTime = Time.time;

        for (int i = 0; i < MAX_HITS; i++)
        {
            hitTimes[i] = currentTime;
        }

        // 셰이더의 배열 유니폼에 매 프레임 데이터 전달
        shieldMaterial.SetFloatArray(HitTimeId, hitTimes);
        shieldMaterial.SetVectorArray(HitPosId, hitPositions);
    }
}