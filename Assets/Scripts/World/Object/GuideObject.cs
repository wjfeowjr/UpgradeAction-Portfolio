using System;
using TMPro;
using UnityEngine;

public enum GuideType
{
    Move,
    Jump,
    Dash,
    Attack,
    DownJump,
}

public class GuideObject : MonoBehaviour
{
    [SerializeField] private GuideType type;
    [SerializeField] private TextMeshPro controlText;
    [SerializeField] private TextMeshPro[] keyTexts;

    public void Setting()
    {
        switch (type)
        {
            case GuideType.Move:
                controlText.text = Services.Get<ILocalization>().GetTalk(30011);
                keyTexts[0].text = KeyInput.Name(InputNames.MoveLeft);
                keyTexts[1].text = KeyInput.Name(InputNames.MoveRight);
                break;
            
            case GuideType.Jump:
                controlText.text = Services.Get<ILocalization>().GetTalk(30012);
                keyTexts[0].text = KeyInput.Name(InputNames.Jump);
                break;
            
            case GuideType.Dash:
                controlText.text = Services.Get<ILocalization>().GetTalk(30013);
                keyTexts[0].text = KeyInput.Name(InputNames.Dash);
                break;
            
            case GuideType.Attack:
                controlText.text = Services.Get<ILocalization>().GetTalk(30014);
                keyTexts[0].text = KeyInput.Name(InputNames.Attack);
                break;

            case GuideType.DownJump:
                controlText.text = Services.Get<ILocalization>().GetTalk(30015);
                keyTexts[0].text = KeyInput.Name(InputNames.MoveDown);
                keyTexts[1].text = KeyInput.Name(InputNames.Jump);
                break;
        }
    }
}
