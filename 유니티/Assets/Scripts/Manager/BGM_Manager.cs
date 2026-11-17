using UnityEngine;
using UnityEngine.SceneManagement;

public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Header("BGM 클립 연결")]
    public AudioClip mainMenuBGM;       // Main Menu 전용
    public AudioClip stageSelectBGM;    // Stage Select 전용
    public AudioClip stage1BGM;         // Stage 1 인게임
    public AudioClip stage2BGM;         // Stage 2 인게임
    public AudioClip stage3BGM;         // Stage 3 인게임
    public AudioClip endingCreditBGM;   // 엔딩 크레딧
    public AudioClip victoryBGM;        // 승리 화면
    public AudioClip defeatBGM;         // 패배 화면

    [Header("보스 BGM")]
    public AudioClip stage2BossBGM;
    public AudioClip stage3BossBGM;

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

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip targetClip = scene.name switch
        {
            "Main Menu" => mainMenuBGM,
            "Stage Select" => stageSelectBGM,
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

    // 승리/패배 화면 전환 시 외부에서 호출
    public void PlayVictoryBGM()
    {
        if (victoryBGM == null || audioSource.clip == victoryBGM) return;
        audioSource.clip = victoryBGM;
        audioSource.Play();
    }

    public void PlayDefeatBGM()
    {
        if (defeatBGM == null || audioSource.clip == defeatBGM) return;
        audioSource.clip = defeatBGM;
        audioSource.Play();
    }

    public void SetVolume(float volume)
    {
        bgmVolume = volume;
        audioSource.volume = volume;
    }

    public void PauseBGM()
    {
        if (audioSource.isPlaying) audioSource.Pause();
    }

    public void ResumeBGM()
    {
        if (!audioSource.isPlaying) audioSource.UnPause();
    }

    public void PlayBossBGM(int stageID)
    {
        AudioClip targetClip = stageID switch
        {
            40001 => stage2BossBGM,
            40002 => stage3BossBGM,
            _ => null
        };

        if (targetClip == null || audioSource == null)
            return;

        if (audioSource.clip == targetClip)
            return;

        audioSource.clip = targetClip;
        audioSource.loop = true;
        audioSource.Play();
    }
}