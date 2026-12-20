// 상점 목록의 한 칸: 아이콘 · 이름 · 가격 · 품절 표시
// 골드가 모자라면 가격만 빨간색 (품절이면 흰색).

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoreItemFrame : ExpansionUiObject
{
    private static readonly Color ShortColor = new Color(1f, 0.25f, 0.25f, 1f);

    [SerializeField] private Image itemImage;
    [SerializeField] private TMP_Text cost;
    [SerializeField] private GameObject soldOutObject;

    public float Height => ((RectTransform)transform).rect.height;

    public void SetData(string itemName, Sprite icon, int price, bool soldOut, bool canAfford)
    {
        SetText(itemName);
        itemImage.sprite = icon;
        cost.text = price.ToString("#,0");
        soldOutObject.SetActive(soldOut);
        cost.color = !soldOut && !canAfford ? ShortColor : Color.white;
    }
}
