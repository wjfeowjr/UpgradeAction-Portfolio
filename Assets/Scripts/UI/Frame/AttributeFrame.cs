// 아이콘 + 테두리가 있는 항목 (스킬, 특성)
// 테두리는 상태에 따라 frameSprite[0](없음 · 꺼짐) / [1](있음 · 켜짐) 으로 바뀐다.

using UnityEngine;
using UnityEngine.UI;

public class AttributeFrame : ExpansionUiObject
{
    [SerializeField] protected Image mainImage;
    [SerializeField] protected Image frameImage;
    [SerializeField] protected Sprite[] frameSprite;

    protected void SetFrame(bool on)
    {
        frameImage.sprite = frameSprite[on ? 1 : 0];
    }
}
