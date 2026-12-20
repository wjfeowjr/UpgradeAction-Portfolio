// 설정 첫 페이지: 게임 · 오디오 · 비디오 · 키보드 · 뒤로

using System;
using UnityEngine;

public class SettingMenuView : PopupPageView
{
    private static readonly int[] ButtonTalks = { 30053, 30054, 30055, 30056, TalkBack };

    [SerializeField] private ExpansionUiObject[] settingButtons;

    private MenuCursor cursor;
    private Action<ESettingPage> open;

    protected override bool BackSound => false;

    public void Bind(Action<ESettingPage> onOpen, Action onClose)
    {
        open = onOpen;
        Bind(onClose);
    }

    protected override void Awake()
    {
        base.Awake();
        cursor = new MenuCursor(settingButtons);
    }

    // 다른 페이지에서 돌아와도 커서는 그대로 둔다 (원본과 같다)
    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Refresh();
    }

    // 팝업을 새로 열 때
    public void ResetCursor() => cursor.Set(0);

    protected override void HandleInput()
    {
        HandleList(cursor, null, Submit);
    }

    private void Submit()
    {
        if (cursor.Index == settingButtons.Length - 1)
        {
            Back();
            return;
        }

        PlaySelect();
        open?.Invoke(ESettingPage.Game + cursor.Index);
    }

    protected override void RefreshTexts()
    {
        for (int i = 0; i < settingButtons.Length && i < ButtonTalks.Length; i++)
            settingButtons[i].SetText(Talk(ButtonTalks[i]));
    }
}
