using UnityEngine;

// 정의 : 효과음(SFX)을 전역에서 재생하는 매니저
// BGM_Manager 오브젝트에 함께 붙이거나 별도 SFX_Manager 오브젝트에 붙임
// DontDestroyOnLoad로 씬 전환 후에도 유지됨
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("타워 공격 효과음 (타워 종류별)")]
    // 0: Purge, 1: QuantumPill, 2: Interrupt
    public AudioClip[] attackSFX;

    [Header("공통 효과음")]
    public AudioClip upgradeSFX;        // 타워 업그레이드 시

    [Header("타워 설치 효과음 (타워 종류별)")]
    // 0: Purge, 1: QuantumPill, 2: Interrupt
    public AudioClip[] placeSFX;

    [Header("UI 버튼 효과음")]
    public AudioClip buttonHoverSFX;    // 버튼 호버 시
    public AudioClip buttonClickSFX;    // 버튼 클릭 시

    [Header("AudioSource 연결 (Inspector에서 직접 연결)")]
    // 이 오브젝트에 AudioSource 컴포넌트 2개를 직접 추가하고 각각 연결
    public AudioSource attackSource;    // 공격음 전용
    public AudioSource oneshotSource;   // 설치/업그레이드/버튼 전용

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float sfxVolume = 1f;

    void Awake()
    {
        // 싱글톤 - 중복 생성 방지
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // PlayerPrefs에서 저장된 볼륨 불러오기
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);
        if (attackSource != null) attackSource.volume = sfxVolume;
        if (oneshotSource != null) oneshotSource.volume = sfxVolume;
    }

    // 외부 호출용 재생 메서드

    // 타워 인덱스 기반 공격 효과음 재생
    public void PlayAttackSFX(int towerIndex)
    {
        if (attackSource == null) return;
        if (attackSFX == null || towerIndex < 0 || towerIndex >= attackSFX.Length) return;
        if (attackSFX[towerIndex] == null) return;
        attackSource.PlayOneShot(attackSFX[towerIndex], sfxVolume);
    }

    // 업그레이드 효과음 재생
    public void PlayUpgradeSFX()
    {
        if (oneshotSource == null) return;
        if (upgradeSFX == null) return;
        oneshotSource.PlayOneShot(upgradeSFX, sfxVolume);
    }

    // 타워 인덱스 기반 설치 효과음 재생
    public void PlayPlaceSFX(int towerIndex)
    {
        if (oneshotSource == null) return;
        if (placeSFX == null || towerIndex < 0 || towerIndex >= placeSFX.Length) return;
        if (placeSFX[towerIndex] == null) return;
        oneshotSource.PlayOneShot(placeSFX[towerIndex], sfxVolume);
    }

    // 버튼 호버 효과음 재생
    public void PlayButtonHoverSFX()
    {
        if (oneshotSource == null) return;
        if (buttonHoverSFX == null) return;
        oneshotSource.PlayOneShot(buttonHoverSFX, sfxVolume);
    }

    // 버튼 클릭 효과음 재생
    public void PlayButtonClickSFX()
    {
        if (oneshotSource == null) return;
        if (buttonClickSFX == null) return;
        oneshotSource.PlayOneShot(buttonClickSFX, sfxVolume);
    }

    // 볼륨 설정 (Settings 슬라이더 연동용)
    public void SetVolume(float volume)
    {
        sfxVolume = volume;
        if (attackSource != null) attackSource.volume = volume;
        if (oneshotSource != null) oneshotSource.volume = volume;
    }
}