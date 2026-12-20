// 스킬 목록의 한 칸. 아직 없는 스킬은 잠금 표시와 "???".

using UnityEngine;

public class AttributeFrame_Skill : AttributeFrame
{
    private const string UnknownName = "???";

    [SerializeField] private GameObject skillObject;
    [SerializeField] private GameObject lockObject;

    public void SetData(bool owned, Sprite icon, string skillName)
    {
        skillObject.SetActive(owned);
        lockObject.SetActive(!owned);
        SetFrame(owned);

        if (owned)
        {
            mainImage.sprite = icon;
            SetText(skillName);
        }
        else
        {
            SetText(UnknownName);
        }
    }
}
