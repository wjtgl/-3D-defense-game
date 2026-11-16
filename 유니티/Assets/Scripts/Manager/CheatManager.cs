using UnityEngine;

/// <summary>
/// 게임 플레이 치트 단축키 F1~F7.
/// 게임을 완전히 종료하면 배속/공격력 배율은 초기화됩니다.
/// 스테이지 선택 F8 치트와는 별도입니다.
/// </summary>
public class CheatManager : MonoBehaviour
{
    public static CheatManager instance;

    [Header("치트 설정")]
    [Min(1)] public int goldAmount = 10000;
    [Min(1)] public int hpChangeAmount = 10;
    [Min(1f)] public float attackMultiplier = 2f;

    // 이동 스크립트가 매 프레임 이 값을 읽도록 연결합니다.
    public static float MonsterSpeedMultiplier { get; private set; } = 1f;

    // 발사 순간 타워가 이 값을 읽도록 연결합니다.
    public static float TowerDamageMultiplier { get; private set; } = 1f;

    private int monsterSpeedStage;
    private static readonly float[] SpeedMultipliers = { 1f, 2f, 4f, 8f };

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) CycleMonsterSpeed();
        if (Input.GetKeyDown(KeyCode.F2)) KillAllMonsters();
        if (Input.GetKeyDown(KeyCode.F3)) DamageBaseHP();
        if (Input.GetKeyDown(KeyCode.F4)) HealBaseHP();
        if (Input.GetKeyDown(KeyCode.F5)) BuffTowerDamage();
        if (Input.GetKeyDown(KeyCode.F6)) NerfTowerDamage();
        if (Input.GetKeyDown(KeyCode.F7)) AddGoldCheat();
    }

    // F1: 2배 -> 4배 -> 8배 -> 기본 1배
    public void CycleMonsterSpeed()
    {
        monsterSpeedStage = (monsterSpeedStage + 1) % SpeedMultipliers.Length;
        MonsterSpeedMultiplier = SpeedMultipliers[monsterSpeedStage];
        Debug.Log($"[Cheat F1] 몬스터 이동속도 {MonsterSpeedMultiplier:0.#}배");
    }

    // F2: 현재 몬스터 전체 제거 (사망 보상/이펙트는 발생하지 않음)
    public void KillAllMonsters()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        int count = 0;
        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;
            Destroy(enemy);
            count++;
        }
        Debug.Log($"[Cheat F2] 몬스터 {count}마리 제거");
    }

    // F3: 기지 체력 감소
    public void DamageBaseHP()
    {
        if (GameManager.instance == null) return;
        GameManager.instance.TakeBaseDamage(hpChangeAmount);
        Debug.Log($"[Cheat F3] 기지 HP -{hpChangeAmount} / 현재 {GameManager.instance.currentBaseHP}");
    }

    // F4: 기지 체력 회복
    public void HealBaseHP()
    {
        if (GameManager.instance == null) return;
        GameManager.instance.currentBaseHP = Mathf.Min(
            GameManager.instance.maxBaseHP,
            GameManager.instance.currentBaseHP + hpChangeAmount
        );
        Debug.Log($"[Cheat F4] 기지 HP +{hpChangeAmount} / 현재 {GameManager.instance.currentBaseHP}");
    }

    // F5: 누를 때마다 타워 피해 배율 증가 (기본 2배씩)
    public void BuffTowerDamage()
    {
        TowerDamageMultiplier *= Mathf.Max(1f, attackMultiplier);
        Debug.Log($"[Cheat F5] 타워 공격력 배율 x{TowerDamageMultiplier:0.##}");
    }

    // F6: 누를 때마다 타워 피해 배율 감소 (F5 변경을 되돌릴 수도 있음)
    public void NerfTowerDamage()
    {
        TowerDamageMultiplier /= Mathf.Max(1f, attackMultiplier);
        Debug.Log($"[Cheat F6] 타워 공격력 배율 x{TowerDamageMultiplier:0.##}");
    }

    // F7: 골드 추가
    public void AddGoldCheat()
    {
        if (MoneyManager.instance == null) return;
        MoneyManager.instance.AddMoney(goldAmount);
        Debug.Log($"[Cheat F7] 골드 +{goldAmount} / 현재 {MoneyManager.instance.currentGold}");
    }

    // 선택 기능: 게임 내 치트 수치 초기화
    public void ResetCheatMultipliers()
    {
        monsterSpeedStage = 0;
        MonsterSpeedMultiplier = 1f;
        TowerDamageMultiplier = 1f;
    }

    private void OnApplicationQuit()
    {
        ResetCheatMultipliers();
    }
}
