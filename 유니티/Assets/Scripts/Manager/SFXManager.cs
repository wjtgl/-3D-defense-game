using UnityEngine;
using UnityEngine.SceneManagement;

public class SFXManager : MonoBehaviour
{
    private static SFXManager _instance;

    public static SFXManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<SFXManager>();

                if (_instance != null)
                    DontDestroyOnLoad(_instance.gameObject);
            }

            return _instance;
        }
    }

    [Header("타워 공격 효과음 (타워 종류별)")]
    public AudioClip[] attackSFX;

    [Header("공통 효과음")]
    public AudioClip upgradeSFX;

    [Header("타워 설치 효과음 (타워 종류별)")]
    public AudioClip[] placeSFX;

    [Header("적 소환 효과음 (적 종류별)")]
    public AudioClip[] spawnSFX;

    [Header("UI 버튼 효과음")]
    public AudioClip buttonHoverSFX;
    public AudioClip buttonClickSFX;

    [Header("AudioSource 연결")]
    public AudioSource attackSource;
    public AudioSource oneshotSource;

    [Header("볼륨 설정")]
    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Header("중앙 타워 피격 효과음")]
    public AudioClip baseDamageSFX;

    [Header("웨이브 카운트다운")]
    public AudioClip waveCountdownSFX;

    [Header("카운트다운 디버그")]
    public bool showCountdownDebug = true;

    private AudioSource countdownSource;
    private bool countdownActive;
    private bool countdownPaused;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // 기존 AudioSource를 우선 사용
        AudioSource[] sources = GetComponents<AudioSource>();

        if (attackSource == null)
        {
            attackSource = sources.Length > 0
                ? sources[0]
                : gameObject.AddComponent<AudioSource>();
        }

        if (oneshotSource == null)
        {
            foreach (AudioSource source in sources)
            {
                if (source != attackSource)
                {
                    oneshotSource = source;
                    break;
                }
            }

            if (oneshotSource == null)
                oneshotSource = gameObject.AddComponent<AudioSource>();
        }

        attackSource.spatialBlend = 0f;
        oneshotSource.spatialBlend = 0f;

        // 다른 효과음과 독립적으로 중단할 수 있는 전용 소스
        EnsureCountdownSource();

        sfxVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("SFXVolume", 1f)
        );

        UpdateAudioSourcesVolume();
    }

    private void OnEnable()
    {
        if (_instance == this)
            SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        StopWaveCountdownSFX();
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopWaveCountdownSFX();
    }

    private void EnsureCountdownSource()
    {
        if (countdownSource != null)
            return;

        countdownSource = gameObject.AddComponent<AudioSource>();
        countdownSource.playOnAwake = false;
        countdownSource.loop = false;
        countdownSource.spatialBlend = 0f;
        countdownSource.volume = sfxVolume;
        countdownSource.mute = false;

        if (oneshotSource != null)
        {
            countdownSource.outputAudioMixerGroup =
                oneshotSource.outputAudioMixerGroup;
        }
    }

    private void Update()
    {
        if (!countdownActive || countdownSource == null)
            return;

        // ゲーム速度に合わせてカウントダウンを一時停止・再開
        if (Time.timeScale <= 0f)
        {
            if (!countdownPaused)
            {
                countdownSource.Pause();
                countdownPaused = true;
            }

            return;
        }

        countdownSource.pitch = Time.timeScale;

        if (countdownPaused)
        {
            countdownSource.UnPause();
            countdownPaused = false;
        }
    }

    private void UpdateAudioSourcesVolume()
    {
        if (attackSource != null)
            attackSource.volume = sfxVolume;

        if (oneshotSource != null)
            oneshotSource.volume = sfxVolume;

        if (countdownSource != null)
            countdownSource.volume = sfxVolume;
    }

    private AudioSource GetOneShotSource()
    {
        return oneshotSource != null
            ? oneshotSource
            : attackSource;
    }

    public void PlayUpgradeSFX()
    {
        AudioSource source = GetOneShotSource();

        if (source == null || upgradeSFX == null)
            return;

        source.PlayOneShot(upgradeSFX, 1f);
    }

    public void PlayAttackSFX(int towerIndex)
    {
        if (attackSource == null || attackSFX == null)
            return;

        if (towerIndex < 0 || towerIndex >= attackSFX.Length)
            return;

        if (attackSFX[towerIndex] == null)
            return;

        attackSource.PlayOneShot(attackSFX[towerIndex], 1f);
    }

    public void PlayPlaceSFX(int towerIndex)
    {
        AudioSource source = GetOneShotSource();

        if (source == null || placeSFX == null)
            return;

        if (towerIndex < 0 || towerIndex >= placeSFX.Length)
            return;

        if (placeSFX[towerIndex] == null)
            return;

        source.PlayOneShot(placeSFX[towerIndex], 1f);
    }

    public void PlaySpawnSFX(int enemyIndex)
    {
        AudioSource source = GetOneShotSource();

        if (source == null || spawnSFX == null)
            return;

        if (enemyIndex < 0 || enemyIndex >= spawnSFX.Length)
            return;

        if (spawnSFX[enemyIndex] == null)
            return;

        source.PlayOneShot(spawnSFX[enemyIndex], 1f);
    }

    public void PlayButtonHoverSFX()
    {
        AudioSource source = GetOneShotSource();

        if (source == null || buttonHoverSFX == null)
            return;

        source.PlayOneShot(buttonHoverSFX, 1f);
    }

    public void PlayButtonClickSFX()
    {
        AudioSource source = GetOneShotSource();

        if (source == null || buttonClickSFX == null)
            return;

        source.PlayOneShot(buttonClickSFX, 1f);
    }

    public void PlayBaseDamageSFX()
    {
        AudioSource source = GetOneShotSource();

        if (source == null || baseDamageSFX == null)
            return;

        source.PlayOneShot(baseDamageSFX, 1f);
    }

    public void PlayWaveCountdownSFX(float remainingSeconds)
    {
        EnsureCountdownSource();
        StopWaveCountdownSFX();

        if (waveCountdownSFX == null)
        {
            Debug.LogWarning(
                "[Countdown] 실행 중인 SFXManager에 " +
                "Wave Countdown SFX 음원이 없습니다.",
                this
            );
            return;
        }

        if (remainingSeconds <= 0f)
            return;

        // 5초 전체 음원 기준:
        // 남은 시간이 3초라면 파일의 2초 지점부터 재생
        float offset = Mathf.Max(0f, 5f - remainingSeconds);

        if (offset >= waveCountdownSFX.length)
        {
            Debug.LogWarning(
                $"[Countdown] 재생 위치가 음원 길이를 초과했습니다. " +
                $"위치: {offset:F2}초 / " +
                $"음원: {waveCountdownSFX.length:F2}초",
                this
            );
            return;
        }

        countdownSource.clip = waveCountdownSFX;
        countdownSource.volume = sfxVolume;
        countdownSource.pitch =
            Time.timeScale > 0f ? Time.timeScale : 1f;
        countdownSource.time = offset;

        countdownActive = true;
        countdownPaused = false;

        countdownSource.Play();

        if (Time.timeScale <= 0f)
        {
            countdownSource.Pause();
            countdownPaused = true;
        }

        if (showCountdownDebug)
        {
            Debug.Log(
                $"[Countdown] 재생 요청: {waveCountdownSFX.name}" +
                $" | 남은 시간: {remainingSeconds:F2}" +
                $" | 음원 길이: {waveCountdownSFX.length:F2}" +
                $" | 볼륨: {sfxVolume:F2}" +
                $" | 재생 상태: {countdownSource.isPlaying}",
                this
            );
        }
    }

    public void StopWaveCountdownSFX()
    {
        countdownActive = false;
        countdownPaused = false;

        if (countdownSource != null)
            countdownSource.Stop();
    }

    public void SetVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateAudioSourcesVolume();
    }
}