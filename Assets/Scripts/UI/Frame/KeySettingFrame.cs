// 키 설정 항목 (동작 이름 + 지정된 키)

using TMPro;
using UnityEngine;

public class KeySettingFrame : ExpansionUiObject
{
    private const string WaitingText = "...";

    [SerializeField] private TMP_Text keyText;

    public void SetData(string label, string keyName)
    {
        SetText(label);
        keyText.text = keyName;
    }

    // 새 키 입력을 기다리는 중
    public void SetWaiting()
    {
        keyText.text = WaitingText;
    }
}
