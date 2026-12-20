// 일시정지 (게임 중 Esc). 시간을 멈추고 페이드로 열린다.
// 계속하기 · 설정(설정 팝업을 위에 연다) · 마을로 돌아가기(스테이지에서만, 베이스캠프로) · 메인 메뉴로(타이틀 씬으로) 중에서 고른다.
// Esc 는 계속하기.

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class PausePopup : PopupBase
{
    private const float FadeTime = 0.2f;

    [SerializeField] private PauseView pauseView;

    private Action openSetting;
    private Action returnToVillage;
    private Action returnToTitle;
    private bool isWaiting; // 설정 팝업이 위에 열려 있거나 씬을 바꾸는 중

    // onReturnToVillage 가 null 이면 마을로 돌아가기를 숨긴다
    public void Open(Action onSetting, Action onReturnToVillage, Action onReturnToTitle)
    {
        openSetting = onSetting;
        returnToVillage = onReturnToVillage;
        returnToTitle = onReturnToTitle;
        isWaiting = false;

        gameObject.SetActive(true);
        pauseView.Setup(showVillage: returnToVillage != null);
        pauseView.SetTexts(localization);
        FadeOpen(FadeTime, timeStop: true, playSound: false).Forget();
    }

    // 위에 연 설정 팝업이 닫혔을 때 (언어가 바뀌었을 수 있다)
    public void SettingClosed()
    {
        isWaiting = false;
        pauseView.SetTexts(localization);
    }

    private void Update()
    {
        if (!IsOpenComplete || isWaiting)
            return;

        if (input.Up)
            Move(-1);
        if (input.Down)
            Move(1);
        if (input.Submit)
            Submit();
        if (input.Cancel)
            Resume();
    }

    private void Move(int dir)
    {
        pauseView.Move(dir);
        sound.Play(UISounds.Move);
    }

    private void Submit()
    {
        switch (pauseView.Current)
        {
            case EPauseMenu.Resume:
                Resume();
                break;
            case EPauseMenu.Setting:
                isWaiting = true;
                sound.Play(UISounds.Select);
                openSetting?.Invoke();
                break;
            case EPauseMenu.Village:
                Leave(returnToVillage);
                break;
            case EPauseMenu.Return:
                Leave(returnToTitle);
                break;
        }
    }

    private void Resume()
    {
        FadeClose(FadeTime, playSound: true).Forget();
    }

    // 원본처럼 시간이 멈춘 채로 화면이 어두워지며 넘어간다. 팝업은 씬이 바뀔 때 PopupCanvas 가 닫는다.
    private void Leave(Action leave)
    {
        isWaiting = true;
        sound.Play(UISounds.Fade);
        leave?.Invoke();
    }
}
