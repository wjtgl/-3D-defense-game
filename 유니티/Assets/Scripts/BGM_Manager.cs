using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : BGM을 씬 전환에 맞춰 자동으로 바꿔주는 매니저
// BGMManager에 붙이고, DontDestroyOnLoad로 유지됨
// 씬 이름 기준으로 클립을 매핑하니까 빌드 순서 바꿔도 안전함
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Header("BGM 클립 연결")]
    public AudioClip mainMenuBGM;   // Main Menu + Stage Select 공용
    public AudioClip stageBGM;      // Stage 1 (인게임)용

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float bgmVolume = 0.5f;

    private AudioSource audioSource;

    void Awake()
    {
        // 싱글톤 ? 중복 생성 방지
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.volume = bgmVolume;
    }

    void OnEnable()
    {
        // 씬 로드될 때마다 이 함수가 자동으로 호출
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 씬 이름 보고 맞는 BGM으로 교체
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip targetClip = scene.name switch
        {
            "Main Menu" => mainMenuBGM,
            "Stage Select" => mainMenuBGM,  // Main Menu랑 같은 클립 사용
            "Stage 1" => stageBGM,
            _ => null          // 매핑 안 된 씬은 그냥 유지
        };

        // 이미 같은 클립 재생 중이면 굳이 재시작 안함
        if (targetClip == null || audioSource.clip == targetClip) return;

        audioSource.clip = targetClip;
        audioSource.Play();
    }

    // 외부에서 볼륨 바꿀 때 (Settings 슬라이더 연동용)
    public void SetVolume(float volume)
    {
        bgmVolume = volume;
        audioSource.volume = volume;
    }
}