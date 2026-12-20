// 유물 한 칸 (유물 목록 · 장착 슬롯)
// 목록 칸은 누가 장착했는지 그 캐릭터 얼굴을 함께 보여 준다 (isNotEquipView 면 보이지 않는다).

using UnityEngine;
using UnityEngine.UI;

public class RelicFrame : ExpansionUiObject
{
    [SerializeField] private Image relicImage;
    [SerializeField] private Image equipCharacterImage;
    [SerializeField] private GameObject insideObject;
    [SerializeField] private GameObject lockObject;
    [SerializeField] private GameObject equipObject;
    [SerializeField] private bool isNotEquipView;

    // relic 이 없으면 빈 칸, ownerFace 가 없으면 아무도 장착하지 않은 유물
    public void SetData(Sprite relic, Sprite ownerFace)
    {
        bool showOwner = !isNotEquipView && ownerFace;
        equipObject.SetActive(showOwner);
        if (showOwner)
            equipCharacterImage.sprite = ownerFace;

        relicImage.gameObject.SetActive(relic);
        if (relic)
            relicImage.sprite = relic;
    }

    public void ViewSlot()
    {
        insideObject.SetActive(true);
        lockObject.SetActive(false);
    }

    public void LockSlot()
    {
        insideObject.SetActive(false);
        lockObject.SetActive(true);
    }
}
