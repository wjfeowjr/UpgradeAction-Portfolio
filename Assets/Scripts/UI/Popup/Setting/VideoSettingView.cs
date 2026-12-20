// 설정 [비디오] 페이지: 해상도 · 전체 화면 · 수직 동기화 · 기본값 · 뒤로
// 바꾸면 VideoOptions 에 저장되고 화면에 바로 적용된다 (VideoOptionsApplier).

using System;
using UnityEngine;

public class VideoSettingView : PopupPageView
{
    private const int ResolutionRow = 0;
    private const int FullScreenRow = 1;
    private const int VSyncRow = 2;
    private const int DefaultRow = 3;
    private static readonly int[] RowTalks = { 30066, 30067, 30068, TalkDefault, TalkBack };

    [SerializeField] private ExpansionUiObject[] videoFrames;

    private VideoOptions options;
    private MenuCursor cursor;

    protected override void Awake()
    {
        base.Awake();
        options = Services.Get<VideoOptions>();
        cursor = new MenuCursor(videoFrames);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Set(0);
        // Alt+Enter 처럼 밖에서 바뀌어도 표시를 맞춘다
        options.Changed += RefreshValues;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        options.Changed -= RefreshValues;
    }

    protected override void HandleInput()
    {
        HandleList(cursor, Change, Submit);
    }

    private void Change(int dir)
    {
        switch (cursor.Index)
        {
            case ResolutionRow:
                var resolutions = VideoOptions.SupportedResolutions;
                int index = Math.Max(0, Array.IndexOf(resolutions, options.Resolution.Value));
                options.Resolution.Value = resolutions[(index + dir + resolutions.Length) % resolutions.Length];
                break;
            case FullScreenRow:
                options.FullScreen.Value = !options.FullScreen.Value;
                break;
            case VSyncRow:
                options.VSync.Value = !options.VSync.Value;
                break;
            default:
                return;
        }
        PlayMove();
    }

    private void Submit()
    {
        if (cursor.Index == DefaultRow)
        {
            options.ResetToDefault();
            PlaySelect();
        }
        else if (cursor.Index == videoFrames.Length - 1)
        {
            Back();
        }
    }

    protected override void RefreshTexts()
    {
        for (int i = 0; i < videoFrames.Length && i < RowTalks.Length; i++)
            videoFrames[i].SetText(Talk(RowTalks[i]));
        RefreshValues();
    }

    private void RefreshValues()
    {
        var resolution = options.Resolution.Value;
        ((GameFrame)videoFrames[ResolutionRow]).SetData($"{resolution.x} X {resolution.y}");
        ((GameFrame)videoFrames[FullScreenRow]).SetData(OnOff(options.FullScreen.Value));
        ((GameFrame)videoFrames[VSyncRow]).SetData(OnOff(options.VSync.Value));
    }
}
