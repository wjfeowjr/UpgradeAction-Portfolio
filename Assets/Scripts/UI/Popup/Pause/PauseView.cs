// 일시정지 메뉴의 버튼 (계속하기 · 설정 · 마을로 돌아가기 · 메인 메뉴로)
// 마을로 돌아가기는 스테이지에 있을 때만 보인다.

using System.Collections.Generic;
using UnityEngine;

public enum EPauseMenu
{
    Resume,
    Setting,
    Village,
    Return,
}

public class PauseView : MonoBehaviour
{
    private const int TalkResume = 30049;
    private const int TalkSetting = 30026;
    private const int TalkReturn = 30050;
    private const string VillageText = "마을로 돌아가기"; // TODO: Talk.json 으로 옮긴다

    [SerializeField] private ExpansionUiObject resumeButton;
    [SerializeField] private ExpansionUiObject settingButton;
    [SerializeField] private ExpansionUiObject villageButton;
    [SerializeField] private ExpansionUiObject returnButton;

    private readonly List<EPauseMenu> menus = new List<EPauseMenu>();
    private MenuCursor cursor;

    public EPauseMenu Current => menus[cursor.Index];

    // 보일 버튼을 정하고 커서를 맨 위로
    public void Setup(bool showVillage)
    {
        villageButton.gameObject.SetActive(showVillage);

        menus.Clear();
        var buttons = new List<ExpansionUiObject>();
        Add(EPauseMenu.Resume, resumeButton);
        Add(EPauseMenu.Setting, settingButton);
        if (showVillage)
            Add(EPauseMenu.Village, villageButton);
        Add(EPauseMenu.Return, returnButton);

        cursor = new MenuCursor(buttons.ToArray());
        cursor.Set(0);

        void Add(EPauseMenu menu, ExpansionUiObject button)
        {
            menus.Add(menu);
            buttons.Add(button);
        }
    }

    public void Move(int dir) => cursor.Move(dir);

    public void SetTexts(ILocalization localization)
    {
        resumeButton.SetText(localization.GetTalk(TalkResume));
        settingButton.SetText(localization.GetTalk(TalkSetting));
        villageButton.SetText(VillageText);
        returnButton.SetText(localization.GetTalk(TalkReturn));
    }
}
