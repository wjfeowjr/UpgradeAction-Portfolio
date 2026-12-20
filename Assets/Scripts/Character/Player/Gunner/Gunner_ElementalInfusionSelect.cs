// 거너 속성 주입 때 머리 위에 뜨는 선택지 (각 속성의 키 이름 표시)

using UnityEngine;

public class Gunner_ElementalInfusionSelect : MonoBehaviour
{
    [SerializeField] private Keystring iceKeyString;
    [SerializeField] private Keystring lightningKeyString;
    [SerializeField] private Keystring fireKeyString;

    public void SetText(string iceText, string lightningText, string fireText)
    {
        iceKeyString.SetText(iceText);
        lightningKeyString.SetText(lightningText);
        fireKeyString.SetText(fireText);
    }
}
