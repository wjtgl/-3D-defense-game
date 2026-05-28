using UnityEngine;

// 정의 : 효과음(SFX)을 전역에서 재생하는 매니저
// BGM_Manager 오브젝트에 함께 붙이거나 별도 SFX_Manager 오브젝트에 붙임
// DontDestroyOnLoad로 씬 전환 후에도 유지됨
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
    public AudioClip upgradeSFX;        // 타워 업그레이드 시

    [Header("타워 설치 효과음 (타워 종류별)")]
    public AudioClip[] placeSFX;

    [Header("UI 버튼 효과음")]
    public AudioClip buttonHoverSFX;
    public AudioClip buttonClickSFX;

    [Header("AudioSource 연결 (수동 드래그 강제 고정 모드)")]
    public AudioSource attackSource;
    public AudioSource oneshotSource;

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float sfxVolume = 1f;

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
    }

    private void UpdateAudioSourcesVolume()
    {
        if (attackSource != null) attackSource.volume = sfxVolume;
        if (oneshotSource != null) oneshotSource.volume = sfxVolume;
    }

    // ★★★ [로그 추적 기능이 장착된 업그레이드 사운드 재생 함수] ★★★
    public void PlayUpgradeSFX()
    {
        // 1. 함수 호출 자체를 추적하는 콘솔 로그
        Debug.Log("<color=lime>[사운드 호출]</color> SFXManager가 BuildManager로부터 업그레이드 사운드 재생 신호를 정상적으로 전달받았습니다!");

        if (oneshotSource == null) oneshotSource = GetComponent<AudioSource>();

        if (upgradeSFX == null)
        {
            Debug.LogError("[사운드 에러] 인스펙터 창에 'Upgrade SFX' 음원 파일이 등록되지 않았습니다!");
            return;
        }

        // ★ [테스트 치트키]: 만약 이 로그가 뜨는데도 소리가 안 난다면 100% 음원 파일이 깨진 것입니다.
        // 정 안 들리시면 아래 코드의 주석(//)을 해제해서 잘 들리는 설치 사운드로 대신 재생해볼 수 있습니다.
        // oneshotSource.PlayOneShot(placeSFX[0], 1f); // ◀ 테스트용 (Purge 설치음 강제 재생)

        oneshotSource.PlayOneShot(upgradeSFX, 1f);
        Debug.Log($"<color=cyan>[사운드 격발]</color> 스피커 컴포넌트({oneshotSource.gameObject.name})를 통해 [{upgradeSFX.name}] 파일을 100% 실행했습니다!");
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
}