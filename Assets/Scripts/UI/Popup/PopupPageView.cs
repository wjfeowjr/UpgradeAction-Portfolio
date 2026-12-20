// 여러 페이지로 된 팝업(설정, 캐릭터)의 한 페이지 공통 부분
// 페이지가 바뀐 그 프레임에는 입력을 받지 않는다 (같은 Enter 가 두 페이지에서 처리되는 것 방지).
// 팝업의 열림 연출이 끝나야 입력을 받는다. 언어가 바뀌면 글자를 다시 쓴다.

using System;
using UnityEngine;

public abstract class PopupPageView : MonoBehaviour
{
    protected const int TalkBack = 30070;
    protected const int TalkDefault = 30069;
    protected const int TalkOff = 30033;
    protected const int TalkOn = 30034;

    protected IMenuInput input;
    protected ISoundPlayer sound;
    protected ILocalization localization;

    private Action back;
    private int enabledFrame = -1;

    // 열림 연출이 끝났는가 (팝업이 알려 준다)
    public Func<bool> CanInput { private get; set; } = () => true;

    public void Bind(Action onBack)
    {
        back = onBack;
    }

    protected virtual void Awake()
    {
        input = Services.Get<IMenuInput>();
        sound = Services.Get<ISoundPlayer>();
        localization = Services.Get<ILocalization>();
    }

    protected virtual void OnEnable()
    {
        enabledFrame = Time.frameCount;
        localization.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    protected virtual void OnDisable()
    {
        localization.LanguageChanged -= RefreshTexts;
    }

    private void Update()
    {
        if (Time.frameCount == enabledFrame || !CanInput())
            return;

        HandleInput();
    }

    protected abstract void HandleInput();
    protected abstract void RefreshTexts();

    protected string Talk(int idx) => localization.GetTalk(idx);
    protected string OnOff(bool on) => Talk(on ? TalkOn : TalkOff);

    protected void PlayMove() => sound.Play(UISounds.Move);
    protected void PlaySelect() => sound.Play(UISounds.Select);

    // 뒤로 갈 때 취소음을 내는가 (팝업을 닫는 첫 페이지는 닫힘 연출음만 난다)
    protected virtual bool BackSound => true;

    protected void Back()
    {
        if (BackSound)
            sound.Play(UISounds.Cancel);
        back?.Invoke();
    }

    // 상하 이동 · 좌우 값 변경 · 결정 · 취소를 한 번에 처리하는 목록형 페이지용
    protected void HandleList(MenuCursor cursor, Action<int> change, Action submit)
    {
        if (input.Up)
        {
            cursor.Move(-1);
            PlayMove();
        }
        if (input.Down)
        {
            cursor.Move(1);
            PlayMove();
        }
        if (change != null && input.Left)
            change(-1);
        if (change != null && input.Right)
            change(1);
        if (input.Submit)
            submit();
        if (input.Cancel)
            Back();
    }
}
