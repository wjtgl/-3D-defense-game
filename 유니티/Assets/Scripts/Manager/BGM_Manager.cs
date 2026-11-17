using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Header("BGM 클립 연결")]
    public AudioClip mainMenuBGM;
    public AudioClip stageSelectBGM;
    public AudioClip stage1BGM;
    public AudioClip stage2BGM;
    public AudioClip stage3BGM;
    public AudioClip endingCreditBGM;
    public AudioClip victoryBGM;
    public AudioClip defeatBGM;

    [Header("보스 BGM")]
    public AudioClip stage2BossBGM;
    public AudioClip stage3BossBGM;

    [Header("볼륨 설정")]
    [Range(0f, 1f)]
    public float bgmVolume = 0.5f;

    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = bgmVolume;
    }

    private void OnEnable()
    {
        if (Instance == this)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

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

        PlayBGM(targetClip);
    }

    private void PlayBGM(AudioClip clip)
    {
        if (audioSource == null || clip == null)
            return;

        if (audioSource.clip == clip)
            return;

        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.Play();
    }

    public void PlayBossBGM(int stageID)
    {
        AudioClip targetClip = stageID switch
        {
            40001 => stage2BossBGM,
            40002 => stage3BossBGM,
            _ => null
        };

        if (targetClip == null)
        {
            Debug.LogWarning(
                $"[BGMManager] 스테이지 {stageID} 보스 음원이 없습니다."
            );
            return;
        }

        PlayBGM(targetClip);

        Debug.Log(
            $"[BGMManager] 보스 BGM 전환: {targetClip.name}"
        );
    }

    public void PlayVictoryBGM()
    {
        PlayBGM(victoryBGM);
    }

    public void PlayDefeatBGM()
    {
        PlayBGM(defeatBGM);
    }

    public void SetVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);

        if (audioSource != null)
            audioSource.volume = bgmVolume;
    }

    public void PauseBGM()
    {
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Pause();
    }

    public void ResumeBGM()
    {
        if (audioSource != null)
            audioSource.UnPause();
    }
}