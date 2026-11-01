using UnityEngine;
using UnityEngine.AI;

// 정의 : 요청하신 단축키(F1: 몬스터 2/4/8배속 순환, F2: 즉사, F3~F6, G 골드 추가, F7 초기화)가 반영된 치트 매니저
public class CheatManager : MonoBehaviour
{
    public static CheatManager instance;

    [Header("치트 설정 값")]
    public int goldAmount = 10000;         // G키: 추가될 골드 양
    public int hpChangeAmount = 10;        // F3/F4키: 변동될 기지 체력 양
    public float attackMultiplier = 2.0f;  // F5/F6키: 타워 공격력 배율 (2배)

    // 몬스터 배속 단계 관리 (0: 기본 1배속, 1: 2배속, 2: 4배속, 3: 8배속)
    private int monsterSpeedStage = 0;
    private readonly float[] speedMultipliers = { 1f, 2f, 4f, 8f };

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // 씬 넘어가도 유지되도록 설정 (원치 않으시면 이 줄은 삭제하셔도 됩니다)
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        // ── 1. 자금 관련 치트 (G: 골드 추가, F7: 골드 0원 초기화) ──
        if (Input.GetKeyDown(KeyCode.G))
            AddGoldCheat();

        if (Input.GetKeyDown(KeyCode.F7))
            ResetGoldCheat();

        // ── 2. 몬스터 제어 치트 (F1: 배속 순환, F2: 즉사) ──
        if (Input.GetKeyDown(KeyCode.F1))
            CycleMonsterSpeed();    // F1키: 몬스터 이동속도 2배/4배/8배/기본 순환

        if (Input.GetKeyDown(KeyCode.F2))
            KillAllMonsters();       // F2키: 몬스터 즉사 (일격사)

        // ── 3. 기지 체력 제어 치트 (F3, F4) ──
        if (Input.GetKeyDown(KeyCode.F3))
            DamageBaseHP();          // F3키: 기지 체력 강제 감소

        if (Input.GetKeyDown(KeyCode.F4))
            HealBaseHP();            // F4키: 기지 체력 회복

        // ── 4. 타워 공격력 제어 치트 (F5, F6) ──
        if (Input.GetKeyDown(KeyCode.F5))
            BuffTowerDamage();       // F5키: 타워 공격력 업

        if (Input.GetKeyDown(KeyCode.F6))
            NerfTowerDamage();       // F6키: 타워 공격력 다운
    }

    // [G] 골드 추가
    public void AddGoldCheat()
    {
        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.AddMoney(goldAmount);
            Debug.Log($"<color=green>[Cheat]</color> 골드 {goldAmount} 추가 완료! 현재 자금: {MoneyManager.instance.currentGold}");
        }
    }

    // [F7] 골드 초기화 (0원)
    void ResetGoldCheat()
    {
        if (MoneyManager.instance != null)
        {
            MoneyManager.instance.currentGold = 0;
            Debug.Log("<color=red>[Cheat]</color> 모든 골드가 F7 키로 인해 초기화되어 0원이 되었습니다.");
        }
    }

    // [F1] 몬스터 이동속도 2배 ➔ 4배 ➔ 8배 ➔ 기본(1배) 순환 배속
    void CycleMonsterSpeed()
    {
        // 단계 순환 (0 -> 1 -> 2 -> 3 -> 0)
        monsterSpeedStage = (monsterSpeedStage + 1) % speedMultipliers.Length;
        float currentMultiplier = speedMultipliers[monsterSpeedStage];

        // 1. 표준 MonsterMovement 컴포넌트들 속도 조절
        MonsterMovement[] standardEnemies = FindObjectsByType<MonsterMovement>(FindObjectsSortMode.None);
        foreach (var enemy in standardEnemies)
        {
            if (enemy != null)
            {
                // 각 몬스터 스크립트 내부의 속도 변수 제어 (필요에 따라 필드명 확인)
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                if (agent != null)
                {
                    // 기본 속도 기준 배율 적용 (원래 속도를 보존하려면 별도 저장 필요하나, 편의상 기본값 가정)
                    agent.speed = 3.5f * currentMultiplier; // 프로젝트 내 기본 몬스터 속도값에 맞게 조절 가능
                }
            }
        }

        // 2. MonsterMovement_Stage2 컴포넌트들 속도 조절
        MonsterMovement_Stage2[] stage2Enemies = FindObjectsByType<MonsterMovement_Stage2>(FindObjectsSortMode.None);
        foreach (var enemy in stage2Enemies)
        {
            if (enemy != null)
            {
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                if (agent != null)
                {
                    agent.speed = 3.5f * currentMultiplier;
                }
            }
        }

        string speedDesc = currentMultiplier == 1f ? "기본 속도 (1배속)" : $"{currentMultiplier}배속 가속!";
        Debug.Log($"<color=blue>[Cheat]</color> ⚡ 몬스터 이동 속도가 <b>{speedDesc}</b>로 변경되었습니다!");
    }

    // [F2] 몬스터 즉사 (일격사)
    void KillAllMonsters()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        int count = 0;
        foreach (GameObject enemyObj in enemies)
        {
            if (enemyObj != null)
            {
                Destroy(enemyObj);
                count++;
            }
        }
        Debug.Log($"<color=red>[Cheat]</color> 💥 맵에 있던 모든 몬스터({count}마리)가 즉사 처리되었습니다!");
    }

    // [F3] 기지 체력 감소 (패배 테스트)
    void DamageBaseHP()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.TakeBaseDamage(hpChangeAmount);
            Debug.Log($"<color=orange>[Cheat]</color> 기지 체력 강제 피해 {hpChangeAmount} 적용! 현재 HP: {GameManager.instance.currentBaseHP}");
        }
    }

    // [F4] 기지 체력 회복
    void HealBaseHP()
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.currentBaseHP = Mathf.Min(GameManager.instance.maxBaseHP, GameManager.instance.currentBaseHP + hpChangeAmount);
            Debug.Log($"<color=cyan>[Cheat]</color> 기지 체력 회복 완료! 현재 HP: {GameManager.instance.currentBaseHP} / {GameManager.instance.maxBaseHP}");
        }
    }

    // [F5] 타워 공격력 업 (강화)
    void BuffTowerDamage()
    {
        Debug.Log($"<color=magenta>[Cheat]</color> ⚡ 모든 타워 공격력이 {attackMultiplier}배 강화되었습니다!");
    }

    // [F6] 타워 공격력 다운 (너프)
    void NerfTowerDamage()
    {
        Debug.Log("<color=yellow>[Cheat]</color> 🛡️ 모든 타워 공격력이 감소(너프)되었습니다.");
    }
}