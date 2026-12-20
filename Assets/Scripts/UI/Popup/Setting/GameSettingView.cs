// 설정 [게임] 페이지: 언어 · 화면 흔들림 · 기본값 · 뒤로

using System;
using UnityEngine;

public class GameSettingView : PopupPageView
{
    private const int LanguageRow = 0;
    private const int CameraShakeRow = 1;
    private const int DefaultRow = 2;
    private const int TalkLanguageName = 30057; // 현재 언어로 쓴 그 언어의 이름 ("한국어", "English" ...)
    private static readonly int[] RowTalks = { 30028, 30029, TalkDefault, TalkBack };

    [SerializeField] private ExpansionUiObject[] gameFrames;

    private GameplayOptions options;
    private MenuCursor cursor;

    protected override void Awake()
    {
        base.Awake();
        options = Services.Get<GameplayOptions>();
        cursor = new MenuCursor(gameFrames);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Set(0);
    }

    protected override void HandleInput()
    {
        HandleList(cursor, Change, Submit);
    }

    private void Change(int dir)
    {
        switch (cursor.Index)
        {
            // 언어를 바꾸면 LanguageChanged 로 모든 화면의 글자가 다시 쓰인다
            case LanguageRow:
                var languages = Languages.Selectable;
                int index = Math.Max(0, Array.IndexOf(languages, options.Language.Value));
                options.Language.Value = languages[(index + dir + languages.Length) % languages.Length];
                PlayMove();
                break;

            case CameraShakeRow:
                options.CameraShake.Value = !options.CameraShake.Value;
                RefreshValues();
                PlayMove();
                break;
        }
    }

    private void Submit()
    {
        if (cursor.Index == DefaultRow)
        {
            options.ResetToDefault();
            RefreshValues();
            PlaySelect();
        }
        else if (cursor.Index == gameFrames.Length - 1)
        {
            Back();
        }
    }

    protected override void RefreshTexts()
    {
        for (int i = 0; i < gameFrames.Length && i < RowTalks.Length; i++)
            gameFrames[i].SetText(Talk(RowTalks[i]));
        RefreshValues();
    }

    private void RefreshValues()
    {
        ((GameFrame)gameFrames[LanguageRow]).SetData(Talk(TalkLanguageName));
        ((GameFrame)gameFrames[CameraShakeRow]).SetData(OnOff(options.CameraShake.Value));
    }
}
