// 설정 팝업: 첫 페이지(메뉴)에서 게임 · 오디오 · 비디오 · 키보드 페이지로 들어가고, 뒤로 하면 메뉴로 돌아온다.
// 페이드로 열리고 닫힌다. 제목은 지금 페이지 이름이다.

using System;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public enum ESettingPage
{
    Menu,
    Game,
    Audio,
    Video,
    Keyboard,
}

public class SettingPopup : PopupBase
{
    private const float FadeTime = 0.2f;
    private static readonly int[] TitleTalks = { 30026, 30053, 30054, 30055, 30056 }; // ESettingPage 순서

    [SerializeField] private TMP_Text settingText;
    [SerializeField] private SettingMenuView settingView;
    [SerializeField] private GameSettingView gameView;
    [SerializeField] private AudioSettingView audioView;
    [SerializeField] private VideoSettingView videoView;
    [SerializeField] private KeySettingView keyboardView;

    private PopupPageView[] pages;
    private ESettingPage page;
    private Action closed;

    protected override void Awake()
    {
        base.Awake();
        pages = new PopupPageView[] { settingView, gameView, audioView, videoView, keyboardView };

        settingView.Bind(Show, Close);
        foreach (var view in pages)
        {
            if (view != settingView)
                view.Bind(() => Show(ESettingPage.Menu));
            view.CanInput = () => IsOpenComplete;
        }
    }

    private void OnEnable()
    {
        localization.LanguageChanged += RefreshTitle;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        localization.LanguageChanged -= RefreshTitle;
    }

    // timeStop: 게임 중에 열면 시간을 멈춘다 (타이틀에서는 멈추지 않는다)
    public void Open(bool timeStop, Action onClosed)
    {
        closed = onClosed;
        gameObject.SetActive(true);
        Show(ESettingPage.Menu);
        settingView.ResetCursor();
        FadeOpen(FadeTime, timeStop, playSound: false).Forget();
    }

    private void Show(ESettingPage next)
    {
        page = next;
        for (int i = 0; i < pages.Length; i++)
            pages[i].gameObject.SetActive(i == (int)page);
        RefreshTitle();
    }

    private void Close()
    {
        if (!IsOpenComplete)
            return;

        CloseAsync().Forget();
    }

    private async UniTaskVoid CloseAsync()
    {
        await FadeClose(FadeTime, playSound: true);
        closed?.Invoke();
    }

    private void RefreshTitle()
    {
        settingText.text = localization.GetTalk(TitleTalks[(int)page]);
    }
}
