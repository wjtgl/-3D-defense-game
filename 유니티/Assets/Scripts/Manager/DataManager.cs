using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class TowerData
{
    public int ID; public string ID_Name; public string Tower_Name; public int Level;
    public string Upgrade_Name; public int Type; public int Attack_Type; public int Detection;
    public int TWR_Skill_ID; public int Damage; public float Attack_Speed; public int Range;
    public float DPS; public int Upgrade_Cost; public int Total_Cost; public int Sell_Price; public int Place_Cost;
}

[System.Serializable]
public class EnemyData
{
    public int ID; public string ID_Name; public string Enemy_Name; public int Type;
    public float Move_Speed; public int HP; public int Shield; public int Kill_Reward;
    public bool Is_Air; public bool Is_Stealth; public int ENM_Skill_ID; public bool Debuff_Immune;
    public bool Is_Evolvable; public int ENM_EVO; public int ENM_DMG;
}

[System.Serializable]
public class SkillData
{
    public int ID; public string ID_Skill; public int Actor_Type; public int Skill_Type;
    public float Debuff_Duration; public float Skill_Cooldown; public int Slow_percent; public int SMN_ID; public int SMN_Count;
}

[System.Serializable]
public class WaveData
{
    public int ID; public string ID_Name; public int Stage_ID; public int Enemy_ID;
    public int Enemy_Count; public float Spawn_Interval; public int Wave_Type;
    public bool Is_Boss; public int Wave_Intermission; public int ENM_SPP; public int Wave_Time;
}

[System.Serializable]
public class StageData
{
    public int ID; public string ID_Name; public string Stage_Name; public int Total_Waves;
    public int Start_HP; public int Start_Data; public int Unlock_Stage_ID; public int BG_ID;
}

[System.Serializable]
public class RewardData
{
    public int ID; public string Wave_ID; public int Wave_Num; public int Wave_Clear_Reward; public int Max_Amount;
}

[System.Serializable]
public class EvolveData
{
    public int ID;
    public string ID_Name;
    public string Evolve_Name;

    // ★ [정밀 대응 추가]: 엑셀 진화.csv 시트의 'Trigger_Wave' (50001, 50007 등) 컬럼 연동 변수
    public int Trigger_Wave;

    public float Trigger_Time;
    public int Gimmick_Type;
    public float Param_1;
    public float Param_2;
    public int Spawn_Enemy_ID;
    public int Spawn_Count;
    public int Cooldown;
}

public class DataManager : MonoBehaviour
{
    public static DataManager instance;

    [Header("불러온 데이터 전역 리스트")]
    public List<TowerData> towerTable = new List<TowerData>();
    public List<EnemyData> enemyTable = new List<EnemyData>();
    public List<SkillData> skillTable = new List<SkillData>();
    public List<WaveData> waveTable = new List<WaveData>();
    public List<StageData> stageTable = new List<StageData>();
    public List<RewardData> rewardTable = new List<RewardData>();
    public List<EvolveData> evolveTable = new List<EvolveData>();

    void Awake()
    {
        if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); LoadAllTables(); }
        else Destroy(gameObject);
    }

    public void LoadAllTables()
    {
        towerTable = ParseCSVFromAssetsFolder<TowerData>("타워");
        enemyTable = ParseCSVFromAssetsFolder<EnemyData>("적");
        skillTable = ParseCSVFromAssetsFolder<SkillData>("스킬");
        waveTable = ParseCSVFromAssetsFolder<WaveData>("웨이브");
        stageTable = ParseCSVFromAssetsFolder<StageData>("스테이지");
        rewardTable = ParseCSVFromAssetsFolder<RewardData>("재화");
        evolveTable = ParseCSVFromAssetsFolder<EvolveData>("진화");
        Debug.Log("<color=lime><b>[DataManager] Trigger_Wave가 완벽 매핑된 마스터 테이블 상주 완료!</b></color>");
    }

    private List<T> ParseCSVFromAssetsFolder<T>(string fileName) where T : new()
    {
        List<T> resultList = new List<T>();
        string filePath = Path.Combine(Application.dataPath, "csv", fileName + ".csv");
        if (!File.Exists(filePath)) return resultList;

        string[] lines = File.ReadAllText(filePath, System.Text.Encoding.UTF8).Replace("\r", "").Split('\n');
        if (lines.Length <= 4) return resultList;

        string[] headers = lines[2].Split(',');
        for (int h = 0; h < headers.Length; h++) headers[h] = headers[h].Trim();

        for (int i = 4; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            string[] tokens = line.Split(',');
            if (tokens.Length == 0 || string.IsNullOrEmpty(tokens[0].Trim())) continue;

            T dataObject = new T();
            for (int j = 0; j < tokens.Length; j++)
            {
                if (j >= headers.Length) break;
                string headerName = headers[j];
                if (string.IsNullOrEmpty(headerName)) continue;
                string fixedHeader = headerName.Replace(" ", "_").Replace(".", "");

                System.Reflection.FieldInfo field = typeof(T).GetField(fixedHeader) ?? typeof(T).GetField(headerName);
                if (field == null) continue;

                string valueStr = tokens[j].Trim();
                if (string.IsNullOrEmpty(valueStr)) continue;

                try
                {
                    if (field.FieldType == typeof(int)) { if (int.TryParse(valueStr, out int v)) field.SetValue(dataObject, v); }
                    else if (field.FieldType == typeof(float)) { if (float.TryParse(valueStr, out float v)) field.SetValue(dataObject, v); }
                    else if (field.FieldType == typeof(string)) field.SetValue(dataObject, valueStr);
                    else if (field.FieldType == typeof(bool)) field.SetValue(dataObject, valueStr == "1" || valueStr.ToLower() == "true");
                }
                catch (Exception ex) { Debug.LogWarning($"[{fileName}.csv] 파싱 에러 ({i}행 '{headerName}'): {ex.Message}"); }
            }
            resultList.Add(dataObject);
        }
        return resultList;
    }
}