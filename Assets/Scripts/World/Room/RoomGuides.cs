// 조작 안내 팝업 (지도 · 포션 · 캐릭터 창 · 세이브 · 교체 · 대시)
// idx 는 Talk.json 의 40000 + idx (제목), 40100 + idx (설명) 이다. 설명에는 해당 키 이름이 들어간다.

using System.Collections.Generic;

public static class RoomGuides
{
    public static void Show(int idx)
    {
        int talkIdx = idx + 40000;
        int explainIdx = 100;
        string guideTitle = Services.Get<ILocalization>().GetTalk(talkIdx);
        string guideMessage;
        List<string> imagNameList = new List<string>();
        
        switch (idx)
        {
            case 0:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.MiniMap));
                imagNameList.Add($"{ConstValues.Guide}{0}");
                break;
            case 1:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.Potion));
                imagNameList.Add($"{ConstValues.Guide}{1}");
                break;
            case 2:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.CharacterInfo));
                imagNameList.Add($"{ConstValues.Guide}{2}");
                break;
            case 3:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.MoveUp));
                imagNameList.Add($"{ConstValues.Guide}{3}");
                break;
            case 4:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.CharacterInfo));
                imagNameList.Add($"{ConstValues.Guide}{4}");
                break;
            case 5:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.ChangeCharacter));
                imagNameList.Add($"{ConstValues.Guide}{5}");
                imagNameList.Add($"{ConstValues.Guide}{6}");
                break;
            case 6:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.CharacterInfo));
                imagNameList.Add($"{ConstValues.Guide}{7}");
                imagNameList.Add($"{ConstValues.Guide}{8}");
                break;
            case 7:
                guideMessage = string.Format(Services.Get<ILocalization>().GetTalk(talkIdx + explainIdx), KeyInput.Name(InputNames.Dash));
                imagNameList.Add($"{ConstValues.Guide}{9}");
                imagNameList.Add($"{ConstValues.Guide}{10}");
                break;
            default:
                guideMessage = Services.Get<ILocalization>().GetTalk(talkIdx + 100);
                break;
        }

        Services.Get<IPopupService>().OpenGuide(guideTitle, guideMessage, imagNameList, null);
    }
}
