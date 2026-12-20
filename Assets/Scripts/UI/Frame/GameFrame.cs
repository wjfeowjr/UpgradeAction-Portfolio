// 글자 값을 좌우로 바꾸는 설정 항목 (언어, 화면 흔들림, 해상도 ...)

using TMPro;
using UnityEngine;

public class GameFrame : OptionFrame
{
    [SerializeField] private TMP_Text settingValue;

    public void SetData(string value)
    {
        settingValue.text = value;
    }
}
