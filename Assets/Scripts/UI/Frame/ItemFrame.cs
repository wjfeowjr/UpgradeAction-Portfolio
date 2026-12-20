// 아이템 한 칸 (아이콘 + 개수. 2개 이상일 때만 "x 3" 처럼 보인다)

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemFrame : ExpansionUiObject
{
    [SerializeField] private Image itemImage;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private bool hideCount;

    // icon 이 없으면 빈 칸
    public void SetData(Sprite icon, int count)
    {
        itemImage.gameObject.SetActive(icon);
        countText.gameObject.SetActive(icon && !hideCount && count > 1);
        if (!icon)
            return;

        itemImage.sprite = icon;
        countText.text = $"x {count}";
    }
}
