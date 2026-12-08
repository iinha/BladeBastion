using System.Reflection;
using TMPro;
using UnityEngine;

public class PriceTag : MonoBehaviour
{
    [SerializeField] GameObject woodPart;
    [SerializeField] TMP_Text woodText;
    [SerializeField] GameObject goldPart;
    [SerializeField] TMP_Text goldText;
    [SerializeField] Color enoughColor = Color.white;
    [SerializeField] Color missingColor = Color.red;
    public void Show(int wood, int gold)
    {
        ResourceManager bank = ResourceManager.Instance;
        ShowPart(woodPart, woodText, wood, bank.currentWood);
        ShowPart(goldPart, goldText, gold, bank.currentGold);
    }
    void ShowPart(GameObject part, TMP_Text label, int price, int owned)
    {
        part.SetActive(price>0);
        label.text = price.ToString();
        label.color = owned >= price ? enoughColor : missingColor;
    }
}
