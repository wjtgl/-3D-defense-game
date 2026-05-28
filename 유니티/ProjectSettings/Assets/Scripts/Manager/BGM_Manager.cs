using UnityEngine;
using UnityEngine.SceneManagement;

// 정의 : BGM을 씬 전환에 맞춰 자동으로 바꿔주는 매니저
// BGMManager에 붙이고, DontDestroyOnLoad로 유지됨
// 씬 이름 기준으로 클립을 매핑하니까 빌드 순서 바꿔도 안전함
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Header("BGM 클립 연결")]
    public AudioClip mainMenuBGM;       // Main Menu + Stage Select 공용
    public AudioClip stage1BGM;         // Stage 1 인게임
    public AudioClip stage2BGM;         // Stage 2 인게임
    public AudioClip stage3BGM;         // Stage 3 인게임
    public AudioClip endingCreditBGM;   // 엔딩 크레딧

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float bgmVolume = 0.5f;

    private AudioSource audioSource;

    void Awake()
    {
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
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip targetClip = scene.name switch
        {
            "Main Menu" => mainMenuBGM,
            "Stage Select" => mainMenuBGM,
            "Stage 1" => stage1BGM,
            "Stage 2" => stage2BGM,
            "Stage 3" => stage3BGM,
            "Ending Credit" => endingCreditBGM,
            _ => null
        };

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

    // 메뉴 열릴 때 BGM 일시정지
    public void PauseBGM()
    {
        if (audioSource.isPlaying)
            audioSource.Pause();
    }

    // 메뉴 닫힐 때 BGM 재개 (멈춘 지점부터)
    public void ResumeBGM()
    {
        if (!audioSource.isPlaying)
            audioSource.UnPause();
    }
}