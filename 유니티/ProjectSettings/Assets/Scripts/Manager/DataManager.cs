using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ==========================================
// 데이터 테이블 구조 정의
// ==========================================
[Serializable]
public class TowerData { public int ID; public string ID_Name; public string Tower_Name; public int Level; public string Upgrade_Name; public int Type; public int Attack_Type; public int Detection; public int Damage; public float Attack_Speed; public int Range; public float DPS; public int Upgrade_Cost; public int Total_Cost; public int Sell_Price; public int Place_Cost; }

[Serializable]
public class EnemyData
{
    public int ID; public string ID_Name; public string Enemy_Name; public int Type; public int Move_Speed; public int HP; public int Defense; public int Kill_Reward; public bool Is_Air; public bool Is_Stealth; public int Special_Ability; public int Debuff_Immune; public int First_Stage; public int First_Wave;
    public int Attack; // ★ 적.csv 15번째 컬럼 공격력 연동
}

[Serializable]
public class WaveData { public int ID; public string ID_Name; public int Stage_ID; public int Enemy_ID; public int Enemy_Count; public float Spawn_Interval; public int Wave_Type; public bool Is_Boss; public int Wave_Intermission; public int Wave_Time; }

[Serializable]
public class StageData { public int ID; public string ID_Name; public string Stage_Name; public int Total_Waves; public int Start_HP; public int Start_Data; public int Unlock_Stage_ID; public int BG_ID; }

[Serializable]
public class GoodsData { public int ID; public string ID_Name; public string Stage_Name; public int Total_Waves; public int Start_HP; public int Start_Data; public int Unlock_Stage_ID; public int BG_ID; }

[Serializable]
public class DebuffData { public int ID; public string ID_Name; public string Debuff_Name; public string Debuff_Target; public int Duration; public int Cooldown; }

// ==========================================
// 데이터 파싱 매니저
// ==========================================
public class DataManager : MonoBehaviour
{
    public static DataManager instance;

    [Header("통합 데이터베이스 리스트")]
    public List<TowerData> towerTable = new List<TowerData>();
    public List<EnemyData> enemyTable = new List<EnemyData>();
    public List<WaveData> waveTable = new List<WaveData>();
    public List<StageData> stageTable = new List<StageData>();
    public List<GoodsData> goodsTable = new List<GoodsData>();
    public List<DebuffData> debuffTable = new List<DebuffData>();

    void Awake()
    {
        if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }

        LoadAllData();
    }

    void LoadAllData()
    {
        towerTable = ParseTowerCSV("Assets/csv/타워.csv");
        enemyTable = ParseEnemyCSV("Assets/csv/적.csv");
        waveTable = ParseWaveCSV("Assets/csv/웨이브.csv");
        stageTable = ParseStageCSV("Assets/csv/스테이지.csv");
        goodsTable = ParseGoodsCSV("Assets/csv/재화.csv");
        debuffTable = ParseDebuffCSV("Assets/csv/디버프.csv");

        Debug.Log("<color=yellow><b>[DataManager] 모든 CSV 데이터 로드 성공 (공유 위반 차단 적용)</b></color>");
    }

    // --- 기획 설명 헤더 4줄 무시 (i = 4) 및 안전 파싱 로직 ---

    List<TowerData> ParseTowerCSV(string path)
    {
        List<TowerData> l = new List<TowerData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 16 || !int.TryParse(c[0].Trim(), out int id)) continue;

            TowerData data = new TowerData { ID = id, ID_Name = c[1].Trim(), Tower_Name = c[2].Trim(), Upgrade_Name = c[4].Trim() };
            int.TryParse(c[3].Trim(), out data.Level);
            int.TryParse(c[5].Trim(), out data.Type);
            int.TryParse(c[6].Trim(), out data.Attack_Type);
            int.TryParse(c[7].Trim(), out data.Detection);
            int.TryParse(c[8].Trim(), out data.Damage);
            float.TryParse(c[9].Trim(), out data.Attack_Speed);
            int.TryParse(c[10].Trim(), out data.Range);
            float.TryParse(c[11].Trim(), out data.DPS);
            int.TryParse(c[12].Trim(), out data.Upgrade_Cost);
            int.TryParse(c[13].Trim(), out data.Total_Cost);
            int.TryParse(c[14].Trim(), out data.Sell_Price);
            int.TryParse(c[15].Trim(), out data.Place_Cost);
            l.Add(data);
        }
        return l;
    }

    List<EnemyData> ParseEnemyCSV(string path)
    {
        List<EnemyData> l = new List<EnemyData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 15 || !int.TryParse(c[0].Trim(), out int id)) continue; // 공격력 추가로 컬럼 크기 15 체크

            EnemyData data = new EnemyData { ID = id, ID_Name = c[1].Trim(), Enemy_Name = c[2].Trim(), Is_Air = c[8].Trim() == "1", Is_Stealth = c[9].Trim() == "1" };
            int.TryParse(c[3].Trim(), out data.Type);
            int.TryParse(c[4].Trim(), out data.Move_Speed);
            int.TryParse(c[5].Trim(), out data.HP);
            int.TryParse(c[6].Trim(), out data.Defense);
            int.TryParse(c[7].Trim(), out data.Kill_Reward);
            int.TryParse(c[10].Trim(), out data.Special_Ability);
            int.TryParse(c[11].Trim(), out data.Debuff_Immune);
            int.TryParse(c[12].Trim(), out data.First_Stage);
            int.TryParse(c[13].Trim(), out data.First_Wave);
            int.TryParse(c[14].Trim(), out data.Attack); // ★ 공격력 데이터 로드
            l.Add(data);
        }
        return l;
    }

    List<WaveData> ParseWaveCSV(string path)
    {
        List<WaveData> l = new List<WaveData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 10 || !int.TryParse(c[0].Trim(), out int id)) continue;

            WaveData data = new WaveData { ID = id, ID_Name = c[1].Trim(), Is_Boss = c[7].Trim() == "1" };
            int.TryParse(c[2].Trim(), out data.Stage_ID);
            int.TryParse(c[3].Trim(), out data.Enemy_ID);
            int.TryParse(c[4].Trim(), out data.Enemy_Count);
            float.TryParse(c[5].Trim(), out data.Spawn_Interval);
            int.TryParse(c[6].Trim(), out data.Wave_Type);
            int.TryParse(c[8].Trim(), out data.Wave_Intermission);
            int.TryParse(c[9].Trim(), out data.Wave_Time);
            l.Add(data);
        }
        return l;
    }

    List<StageData> ParseStageCSV(string path)
    {
        List<StageData> l = new List<StageData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 8 || !int.TryParse(c[0].Trim(), out int id)) continue;

            StageData data = new StageData { ID = id, ID_Name = c[1].Trim(), Stage_Name = c[2].Trim() };
            int.TryParse(c[3].Trim(), out data.Total_Waves);
            int.TryParse(c[4].Trim(), out data.Start_HP);
            int.TryParse(c[5].Trim(), out data.Start_Data);
            int.TryParse(c[6].Trim(), out data.Unlock_Stage_ID);
            int.TryParse(c[7].Trim(), out data.BG_ID);
            l.Add(data);
        }
        return l;
    }

    List<GoodsData> ParseGoodsCSV(string path)
    {
        List<GoodsData> l = new List<GoodsData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 8 || !int.TryParse(c[0].Trim(), out int id)) continue;

            GoodsData data = new GoodsData { ID = id, ID_Name = c[1].Trim(), Stage_Name = c[2].Trim() };
            int.TryParse(c[3].Trim(), out data.Total_Waves);
            int.TryParse(c[4].Trim(), out data.Start_HP);
            int.TryParse(c[5].Trim(), out data.Start_Data);
            int.TryParse(c[6].Trim(), out data.Unlock_Stage_ID);
            int.TryParse(c[7].Trim(), out data.BG_ID);
            l.Add(data);
        }
        return l;
    }

    List<DebuffData> ParseDebuffCSV(string path)
    {
        List<DebuffData> l = new List<DebuffData>();
        string[] lines = GetLines(path);
        for (int i = 4; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 6 || !int.TryParse(c[0].Trim(), out int id)) continue;

            DebuffData data = new DebuffData { ID = id, ID_Name = c[1].Trim(), Debuff_Name = c[2].Trim(), Debuff_Target = c[3].Trim() };
            int.TryParse(c[4].Trim(), out data.Duration);
            int.TryParse(c[5].Trim(), out data.Cooldown);
            l.Add(data);
        }
        return l;
    }

    // 엑셀 열림 잠금(Sharing Violation) 현상 완벽 방어형 스트림 리더
    string[] GetLines(string filePath)
    {
        string fullPath = Path.Combine(Application.dataPath, "..", filePath);
        if (File.Exists(fullPath))
        {
            try
            {
                using (FileStream fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    using (StreamReader sr = new StreamReader(fs, System.Text.Encoding.UTF8))
                    {
                        return sr.ReadToEnd().Trim().Replace("\r", "").Split('\n');
                    }
                }
            }
            catch (IOException e)
            {
                Debug.LogError($"[DataManager] 파일 공유 위반 발생 (엑셀 창을 닫아주세요): {e.Message}");
                return new string[0];
            }
        }
        Debug.LogError($"[DataManager] 파일을 찾을 수 없습니다: {fullPath}");
        return new string[0];
    }
}