// 캐릭터 창 첫 페이지의 선택 항목 (스킬 · 특성 · 유물 · 아이템)

using TMPro;
using UnityEngine;

public class ChoiceFrameUI : ExpansionUiObject
{
    [SerializeField] private GameObject selectKeyObject;
    [SerializeField] private TMP_Text selectKeyText;

    // 원본처럼 결정 키 표시는 숨겨 둔다
    private void Awake()
    {
        selectKeyObject.SetActive(false);
    }

    public void SetKey(string keyName)
    {
        selectKeyText.text = keyName;
    }
}
