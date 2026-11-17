using UnityEngine;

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
                if (_instance != null) DontDestroyOnLoad(_instance.gameObject);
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
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("중앙 타워 피격 효과음")]
    public AudioClip baseDamageSFX;

    [Header("웨이브 카운트다운")]
    public AudioClip waveCountdownSFX;

    private AudioSource countdownSource;
    private bool countdownActive;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        if (attackSource == null || oneshotSource == null)
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            if (sources.Length >= 2)
            {
                if (attackSource == null) attackSource = sources[0];
                if (oneshotSource == null) oneshotSource = sources[1];
            }
        }

        if (attackSource != null) attackSource.spatialBlend = 0f;
        if (oneshotSource != null) oneshotSource.spatialBlend = 0f;

        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);
        UpdateAudioSourcesVolume();

        countdownSource = gameObject.AddComponent<AudioSource>();
        countdownSource.playOnAwake = false;
        countdownSource.loop = false;
        countdownSource.spatialBlend = 0f;
        countdownSource.volume = sfxVolume;

        // 기존 공통 효과음의 믹서 설정 사용
        if (oneshotSource != null)
            countdownSource.outputAudioMixerGroup =
                oneshotSource.outputAudioMixerGroup;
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

    public void PlayUpgradeSFX()
    {
        Debug.Log("<color=lime>[사운드 호출]</color> 업그레이드 사운드 재생 신호 수신!");

        if (oneshotSource == null) oneshotSource = GetComponent<AudioSource>();

        if (upgradeSFX == null)
        {
            Debug.LogError("[사운드 에러] 'Upgrade SFX' 음원 파일이 등록되지 않았습니다!");
            return;
        }

        oneshotSource.PlayOneShot(upgradeSFX, 1f);
        Debug.Log($"<color=cyan>[사운드 격발]</color> [{upgradeSFX.name}] 재생 완료!");
    }

    public void PlayAttackSFX(int towerIndex)
    {
        if (attackSource == null) return;
        if (attackSFX == null || towerIndex < 0 || towerIndex >= attackSFX.Length) return;
        if (attackSFX[towerIndex] == null) return;

        attackSource.PlayOneShot(attackSFX[towerIndex], 1f);
    }

    public void PlayPlaceSFX(int towerIndex)
    {
        AudioSource targetSpeaker = oneshotSource != null ? oneshotSource : attackSource;
        if (targetSpeaker == null) return;
        if (placeSFX == null || towerIndex < 0 || towerIndex >= placeSFX.Length) return;
        if (placeSFX[towerIndex] == null) return;

        targetSpeaker.PlayOneShot(placeSFX[towerIndex], 1f);
    }

    public void PlaySpawnSFX(int enemyIndex)
    {
        AudioSource targetSpeaker = oneshotSource != null ? oneshotSource : attackSource;
        if (targetSpeaker == null) return;
        if (spawnSFX == null || enemyIndex < 0 || enemyIndex >= spawnSFX.Length) return;
        if (spawnSFX[enemyIndex] == null) return;

        targetSpeaker.PlayOneShot(spawnSFX[enemyIndex], 1f);
    }

    public void PlayButtonHoverSFX()
    {
        AudioSource targetSpeaker = oneshotSource != null ? oneshotSource : attackSource;
        if (targetSpeaker == null || buttonHoverSFX == null) return;

        targetSpeaker.PlayOneShot(buttonHoverSFX, 1f);
    }

    public void PlayButtonClickSFX()
    {
        AudioSource targetSpeaker = oneshotSource != null ? oneshotSource : attackSource;
        if (targetSpeaker == null || buttonClickSFX == null) return;

        targetSpeaker.PlayOneShot(buttonClickSFX, 1f);
    }

    public void SetVolume(float volume)
    {
        sfxVolume = volume;
        UpdateAudioSourcesVolume();
    }

    public void PlayBaseDamageSFX()
    {
        AudioSource targetSpeaker = oneshotSource != null ? oneshotSource : attackSource;
        if (targetSpeaker == null || baseDamageSFX == null) return;
        targetSpeaker.PlayOneShot(baseDamageSFX, 1f);
    }

    public void PlayWaveCountdownSFX(float remainingSeconds)
    {
        if (countdownSource == null || waveCountdownSFX == null)
            return;

        StopWaveCountdownSFX();

        countdownSource.clip = waveCountdownSFX;

        // 대기 시간이 처음부터 5초 미만이라면 해당 구간부터 재생
        float offset = Mathf.Max(0f, 5f - remainingSeconds);

        if (offset >= waveCountdownSFX.length)
            return;

        countdownSource.time = offset;
        countdownSource.pitch =
            Time.timeScale > 0f ? Time.timeScale : 1f;

        countdownActive = true;
        countdownSource.Play();
    }

    public void StopWaveCountdownSFX()
    {
        countdownActive = false;

        if (countdownSource != null)
            countdownSource.Stop();
    }

    private void Update()
    {
        if (!countdownActive || countdownSource == null)
            return;

        // 카운트다운 타이머와 일시정지 및 배속을 맞춤
        if (Time.timeScale <= 0f)
        {
            countdownSource.Pause();
            return;
        }

        countdownSource.pitch = Time.timeScale;
        countdownSource.UnPause();
    }

}