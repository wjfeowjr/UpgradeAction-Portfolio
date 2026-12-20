// 특성 목록의 한 칸 (배움 · 잠김 표시)

using UnityEngine;

public class AttributeFrame_Attribute : AttributeFrame
{
    [SerializeField] private GameObject activeObject;
    [SerializeField] private GameObject iconObject;
    [SerializeField] private GameObject lockObject;

    // 사고팔 때 연출이 나오는 자리
    public Vector3 EffectPos => transform.position;

    public void SetData(Sprite icon, bool isActive, bool isLock)
    {
        mainImage.sprite = icon;
        SetFrame(isActive);
        activeObject.SetActive(isActive);
        iconObject.SetActive(!isLock);
        lockObject.SetActive(isLock);
    }
}
