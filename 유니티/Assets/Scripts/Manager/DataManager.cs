using System;
using System.Collections;
using System.Collections.Generic;
using System.IO; // ★ Assets/csv 폴더의 표준 파일 경로를 탐색하기 위해 필수 추가
using UnityEngine;

// ==========================================================
// 1. 각 CSV 시트 구조와 100% 매칭되는 데이터 모델 클래스들
// ==========================================================

[System.Serializable]
public class TowerData
{
    public int ID;
    public string ID_Name;
    public string Tower_Name;
    public int Level;
    public string Upgrade_Name;
    public int Type;
    public int Attack_Type;
    public int Detection;
    public int TWR_Skill_ID;
    public int Damage;
    public float Attack_Speed;
    public int Range;
    public float DPS;
    public int Upgrade_Cost;
    public int Total_Cost;
    public int Sell_Price;
    public int Place_Cost;
}

[System.Serializable]
public class EnemyData
{
    public int ID;
    public string ID_Name;
    public string Enemy_Name;
    public int Type;
    public float Move_Speed;
    public int HP;
    public int Shield;
    public int Kill_Reward;
    public bool Is_Air;
    public bool Is_Stealth;
    public int ENM_Skill_ID;
    public bool Debuff_Immune;
    public bool Is_Evolvable;
    public int ENM_EVO;
}

[System.Serializable]
public class SkillData
{
    public int ID;
    public string ID_Skill;
    public int Actor_Type;
    public int Skill_Type;
    public float Debuff_Duration;
    public float Skill_Cooldown;
    public int Slow_percent;
    public int SMN_ID;
    public int SMN_Count;
}

[System.Serializable]
public class WaveData
{
    public int ID;
    public string ID_Name;
    public int Stage_ID;
    public int Enemy_ID;
    public int Enemy_Count;
    public float Spawn_Interval;
    public int Wave_Type;
    public bool Is_Boss;
    public int Wave_Intermission;
    public int Wave_Time;
}

[System.Serializable]
public class StageData
{
    public int ID;
    public string ID_Name;
    public string Stage_Name;
    public int Total_Waves;
    public int Start_HP;
    public int Start_Data;
    public int Unlock_Stage_ID;
    public int BG_ID;
}

[System.Serializable]
public class RewardData
{
    public int ID;
    public string Wave_ID;
    public int Wave_Num;
    public int Wave_Clear_Reward;
    public int Max_Amount;
}

[System.Serializable]
public class EvolveData
{
    public int ID;
    public string ID_Name;
    public string Evolve_Name;
    public float Trigger_Time;
    public int Gimmick_Type;
    public float Param_1;
    public float Param_2;
    public int Spawn_Enemy_ID;
    public int Spawn_Count;
    public int Cooldown;
}

// ==========================================================
// 2. CSV 데이터를 통합 로드 및 관리하는 전역 데이터매니저 시스템
// ==========================================================

public class DataManager : MonoBehaviour
{
    public static DataManager instance;

    [Header("불러온 데이터 전역 리스트 (메모리 적재)")]
    public List<TowerData> towerTable = new List<TowerData>();
    public List<EnemyData> enemyTable = new List<EnemyData>();
    public List<SkillData> skillTable = new List<SkillData>();
    public List<WaveData> waveTable = new List<WaveData>();
    public List<StageData> stageTable = new List<StageData>();
    public List<RewardData> rewardTable = new List<RewardData>();
    public List<EvolveData> evolveTable = new List<EvolveData>();

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllTables();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadAllTables()
    {
        // ★ [경로 전면 수정]: Resources 폴더가 아닌 Assets/csv/ 매칭 가동
        towerTable = ParseCSVFromAssetsFolder<TowerData>("타워");
        enemyTable = ParseCSVFromAssetsFolder<EnemyData>("적");
        skillTable = ParseCSVFromAssetsFolder<SkillData>("스킬");
        waveTable = ParseCSVFromAssetsFolder<WaveData>("웨이브");
        stageTable = ParseCSVFromAssetsFolder<StageData>("스테이지");
        rewardTable = ParseCSVFromAssetsFolder<RewardData>("재화");
        evolveTable = ParseCSV<EvolveData>("진화");

        Debug.Log("<color=lime><b>[DataManager] Assets/csv 폴더 내 7대 마스터 테이블 로드 성공!</b></color>");
    }

    /// <summary>
    /// ★ [핵심 신규 엔진]: Resources 폴더 구조를 탈피하고, Assets/csv/ 경로의 진짜 텍스트 파일을 직접 읽어 파싱합니다.
    /// </summary>
    private List<T> ParseCSVFromAssetsFolder<T>(string fileName) where T : new()
    {
        List<T> resultList = new List<T>();

        // 유니티 프로젝트 내부의 Assets/csv/파일이름.csv 전체 물리 경로 합성
        string folderPath = Path.Combine(Application.dataPath, "csv");
        string filePath = Path.Combine(folderPath, fileName + ".csv");

        if (!File.Exists(filePath))
        {
            Debug.LogError($"[DataManager] 에러: 진짜 파일을 찾을 수 없습니다! 타겟 경로 ➡️ Assets/csv/{fileName}.csv");
            return resultList;
        }

        // CSV 원본 파일에서 모든 인코딩 텍스트를 깨지지 않게 읽어오기
        string fileRawText = File.ReadAllText(filePath, System.Text.Encoding.UTF8);

        // 1. [유령 문자 전면 멸균]: 엑셀 인코딩 시 행 끝자리에 숨어 붙는 찌꺼기 문자(\r)를 완전히 공백 세탁합니다.
        string cleanText = fileRawText.Replace("\r", "");

        // 2. 순수 줄바꿈 기호(\n) 기준으로 배열 분할
        string[] lines = cleanText.Split('\n');
        if (lines.Length <= 4) return resultList;

        // 3. 기획서 약속: 2번 인덱스 행에 진짜 영어 변수명 헤더(ID, Stage_ID 등)가 위치함
        string[] headers = lines[2].Split(',');
        for (int h = 0; h < headers.Length; h++)
        {
            headers[h] = headers[h].Trim(); // 영문 컬럼명의 앞뒤 유령 공백 완전 분쇄
        }

        // 4. 진짜 수치 알맹이가 적혀 시작되는 4번 인덱스(5행)부터 끝줄까지 낙오자 없이 완벽 추적 가동!
        for (int i = 4; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] tokens = line.Split(',');

            // 첫 번째 토큰(ID)이 비어있거나 가비지 패딩행(,,,,) 무조건 차단 패스
            if (tokens.Length == 0 || string.IsNullOrEmpty(tokens[0].Trim())) continue;

            T dataObject = new T();

            for (int j = 0; j < tokens.Length; j++)
            {
                if (j >= headers.Length) break;
                string headerName = headers[j];
                if (string.IsNullOrEmpty(headerName)) continue;

                // 엑셀 변수명의 띄어쓰기를 언더바로 보정 치환 (Ex: ID Name -> ID_Name)
                string fixedHeader = headerName.Replace(" ", "_").Replace(".", "");

                System.Reflection.FieldInfo field = typeof(T).GetField(fixedHeader);
                if (field == null) field = typeof(T).GetField(headerName);
                if (field == null) continue;

                string valueStr = tokens[j].Trim();
                if (string.IsNullOrEmpty(valueStr)) continue;

                try
                {
                    if (field.FieldType == typeof(int))
                    {
                        if (int.TryParse(valueStr, out int intVal)) field.SetValue(dataObject, intVal);
                    }
                    else if (field.FieldType == typeof(float))
                    {
                        if (float.TryParse(valueStr, out float floatVal)) field.SetValue(dataObject, floatVal);
                    }
                    else if (field.FieldType == typeof(string))
                    {
                        field.SetValue(dataObject, valueStr);
                    }
                    else if (field.FieldType == typeof(bool))
                    {
                        // 0이 아닌 1 또는 True 문자열 시 참값 주사
                        bool boolVal = (valueStr == "1" || valueStr.ToLower() == "true");
                        field.SetValue(dataObject, boolVal);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[{fileName}.csv] 파싱 방어 조치 ({i}행 컬럼 '{headerName}'): {ex.Message}");
                }
            }
            resultList.Add(dataObject);
        }
        return resultList;
    }

    // 기존 빌드 호환성 보존용 레거시 래퍼 (안전장치)
    private List<T> ParseCSV<T>(string fileName) where T : new()
    {
        return ParseCSVFromAssetsFolder<T>(fileName);
    }
}