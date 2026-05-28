using TMPro;
using UnityEngine;

public class MoneyUI : MonoBehaviour
{
    public TextMeshProUGUI moneyText; // 유니티 인스펙터에서 TMP 연결

    void Update()
    {
        if (MoneyManager.instance != null && moneyText != null)
        {
            // 천 단위 콤마 형식 (예: 1,000)
            moneyText.text = MoneyManager.instance.currentGold.ToString("#,0");
        }
    }
}
