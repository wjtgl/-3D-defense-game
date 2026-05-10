using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ==========================================
// 1. 데이터 구조 정의 (GameData)
// ==========================================
[Serializable] public class TowerData { public int ID; public string ID_Name; public string Tower_Name; public int Level; public string Upgrade_Name; public int Type; public int Attack_Type; public int Detection; public int Damage; public float Attack_Speed; public int Range; public float DPS; public int Upgrade_Cost; public int Total_Cost; public int Sell_Price; public int Place_Cost; }
[Serializable] public class EnemyData { public int ID; public string ID_Name; public string Enemy_Name; public int Type; public int Move_Speed; public int HP; public int Defense; public int Kill_Reward; public bool Is_Air; public bool Is_Stealth; public int Special_Ability; public int Debuff_Immune; public int First_Stage; public int First_Wave; }
[Serializable] public class WaveData { public int ID; public string ID_Name; public int Stage_ID; public int Enemy_ID; public int Enemy_Count; public float Spawn_Interval; public int Wave_Type; public bool Is_Boss; public int Wave_Intermission; public int Wave_Time; }
[Serializable] public class StageData { public int ID; public string ID_Name; public string Stage_Name; public int Total_Waves; public int Start_HP; public int Start_Data; public int Unlock_Stage_ID; public int BG_ID; }
[Serializable] public class GoodsData { public int ID; public string ID_Name; public string Stage_Name; public int Total_Waves; public int Start_HP; public int Start_Gold; public int Unlock_Stage_ID; public int BG_ID; }
[Serializable] public class DebuffData { public int ID; public string ID_Name; public string Debuff_Name; public string Debuff_Target; public int Duration; public int Cooldown; }

// ==========================================
// 2. 데이터 관리 매니저 (DataManager)
// ==========================================
public class DataManager : MonoBehaviour
{
    public static DataManager instance;

    [Header("6개 통합 데이터베이스 리스트")]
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
        // Assets/csv 폴더 경로와 파일명이 정확한지 다시 확인하세요.
        towerTable = ParseTowerCSV("Assets/csv/타워.csv");
        enemyTable = ParseEnemyCSV("Assets/csv/적.csv");
        waveTable = ParseWaveCSV("Assets/csv/웨이브.csv");
        stageTable = ParseStageCSV("Assets/csv/스테이지.csv");
        goodsTable = ParseGoodsCSV("Assets/csv/재화.csv");
        debuffTable = ParseDebuffCSV("Assets/csv/디버프.csv");

        Debug.Log("<color=yellow><b>[DataManager] Assets/csv 데이터 로드 시도 완료!</b></color>");
    }

    // --- 안전한 파싱 함수들 ---

    List<TowerData> ParseTowerCSV(string path)
    {
        List<TowerData> l = new List<TowerData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 16 || !int.TryParse(c[0].Trim(), out int id)) continue; // 숫자가 아니면 건너뜀

            l.Add(new TowerData
            {
                ID = id,
                ID_Name = c[1].Trim(),
                Tower_Name = c[2].Trim(),
                Level = int.Parse(c[3].Trim()),
                Upgrade_Name = c[4].Trim(),
                Type = int.Parse(c[5].Trim()),
                Attack_Type = int.Parse(c[6].Trim()),
                Detection = int.Parse(c[7].Trim()),
                Damage = int.Parse(c[8].Trim()),
                Attack_Speed = float.Parse(c[9].Trim()),
                Range = int.Parse(c[10].Trim()),
                DPS = float.Parse(c[11].Trim()),
                Upgrade_Cost = int.Parse(c[12].Trim()),
                Total_Cost = int.Parse(c[13].Trim()),
                Sell_Price = int.Parse(c[14].Trim()),
                Place_Cost = int.Parse(c[15].Trim())
            });
        }
        return l;
    }

    List<EnemyData> ParseEnemyCSV(string path)
    {
        List<EnemyData> l = new List<EnemyData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 14 || !int.TryParse(c[0].Trim(), out int id)) continue;
            l.Add(new EnemyData { ID = id, ID_Name = c[1].Trim(), Enemy_Name = c[2].Trim(), Type = int.Parse(c[3].Trim()), Move_Speed = int.Parse(c[4].Trim()), HP = int.Parse(c[5].Trim()), Defense = int.Parse(c[6].Trim()), Kill_Reward = int.Parse(c[7].Trim()), Is_Air = c[8].Trim() == "1", Is_Stealth = c[9].Trim() == "1", Special_Ability = int.Parse(c[10].Trim()), Debuff_Immune = int.Parse(c[11].Trim()), First_Stage = int.Parse(c[12].Trim()), First_Wave = int.Parse(c[13].Trim()) });
        }
        return l;
    }

    List<WaveData> ParseWaveCSV(string path)
    {
        List<WaveData> l = new List<WaveData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 10 || !int.TryParse(c[0].Trim(), out int id)) continue;
            l.Add(new WaveData { ID = id, ID_Name = c[1].Trim(), Stage_ID = int.Parse(c[2].Trim()), Enemy_ID = int.Parse(c[3].Trim()), Enemy_Count = int.Parse(c[4].Trim()), Spawn_Interval = float.Parse(c[5].Trim()), Wave_Type = int.Parse(c[6].Trim()), Is_Boss = c[7].Trim() == "1", Wave_Intermission = int.Parse(c[8].Trim()), Wave_Time = int.Parse(c[9].Trim()) });
        }
        return l;
    }

    List<StageData> ParseStageCSV(string path)
    {
        List<StageData> l = new List<StageData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 8 || !int.TryParse(c[0].Trim(), out int id)) continue;
            l.Add(new StageData { ID = id, ID_Name = c[1].Trim(), Stage_Name = c[2].Trim(), Total_Waves = int.Parse(c[3].Trim()), Start_HP = int.Parse(c[4].Trim()), Start_Data = int.Parse(c[5].Trim()), Unlock_Stage_ID = int.Parse(c[6].Trim()), BG_ID = int.Parse(c[7].Trim()) });
        }
        return l;
    }

    List<GoodsData> ParseGoodsCSV(string path)
    {
        List<GoodsData> l = new List<GoodsData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 8 || !int.TryParse(c[0].Trim(), out int id)) continue;
            l.Add(new GoodsData { ID = id, ID_Name = c[1].Trim(), Stage_Name = c[2].Trim(), Total_Waves = int.Parse(c[3].Trim()), Start_HP = int.Parse(c[4].Trim()), Start_Gold = int.Parse(c[5].Trim()), Unlock_Stage_ID = int.Parse(c[6].Trim()), BG_ID = int.Parse(c[7].Trim()) });
        }
        return l;
    }

    List<DebuffData> ParseDebuffCSV(string path)
    {
        List<DebuffData> l = new List<DebuffData>();
        string[] lines = GetLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] c = lines[i].Split(',');
            if (c.Length < 6 || !int.TryParse(c[0].Trim(), out int id)) continue;
            l.Add(new DebuffData { ID = id, ID_Name = c[1].Trim(), Debuff_Name = c[2].Trim(), Debuff_Target = c[3].Trim(), Duration = int.Parse(c[4].Trim()), Cooldown = int.Parse(c[5].Trim()) });
        }
        return l;
    }

    string[] GetLines(string filePath)
    {
        string fullPath = Path.Combine(Application.dataPath, "..", filePath);
        if (File.Exists(fullPath))
        {
            return File.ReadAllText(fullPath).Trim().Replace("\r", "").Split('\n');
        }
        Debug.LogError($"[DataManager] 파일을 찾을 수 없습니다: {fullPath}");
        return new string[0];
    }
}