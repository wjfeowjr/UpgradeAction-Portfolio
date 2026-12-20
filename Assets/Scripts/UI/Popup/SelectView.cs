// 예 / 아니오 선택창의 내용 (문구, 비용, 예 · 아니오 버튼)

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SelectView : MonoBehaviour
{
    private const float SelectedScale = 1.1f;

    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Image goodsIcon;
    [SerializeField] private GameObject goodsObject;
    [SerializeField] private ExpansionUiObject yesObject;
    [SerializeField] private ExpansionUiObject noObject;

    public bool IsYes { get; private set; }

    public void SetData(string message, string yesText, string noText, Sprite goods, int cost, bool yes)
    {
        messageText.text = message;
        yesObject.SetText(yesText);
        noObject.SetText(noText);

        goodsObject.SetActive(goods);
        if (goods)
        {
            goodsIcon.sprite = goods;
            costText.text = cost.ToString();
        }

        Choose(yes);
    }

    public void Choose(bool yes)
    {
        IsYes = yes;
        Highlight(yesObject, yes);
        Highlight(noObject, !yes);
    }

    private static void Highlight(ExpansionUiObject button, bool selected)
    {
        button.SelectObjectActive(selected);
        if (selected)
            button.Expansion(SelectedScale);
        else
            button.Reduction();
    }
}
