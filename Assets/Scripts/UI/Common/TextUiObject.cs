// 글자 하나를 가진 UI 항목 (버튼 · 설정 항목의 이름)

using TMPro;
using UnityEngine;

public class TextUiObject : MonoBehaviour
{
    [SerializeField] protected TMP_Text mainText;

    public void SetText(string text)
    {
        if (mainText)
            mainText.text = text;
    }
}
