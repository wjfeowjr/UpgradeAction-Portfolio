// 게임 오버. 페이드로 열리고, 결정 키를 누르면 페이드로 닫힌 뒤 다시 시작한다.
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class GameOverPopup : PopupBase
{
    private const int TalkTitle = 30019;
    private const int TalkMessage = 30106;
    private const float FadeTime = 0.75f;

    [SerializeField] private PopupGameOverView gameOverView;

    private Action onReplay;
    private bool isClosing;

    public void Open(Action replay)
    {
        // 꺼져 있던 팝업은 켜야 Awake 가 돌아 서비스를 받는다
        gameObject.SetActive(true);
        onReplay = replay;
        isClosing = false;
        gameOverView.SetModel(localization.GetTalk(TalkTitle),
            string.Format(localization.GetTalk(TalkMessage), KeyInput.Name(InputNames.Submit)));
        OpenAsync().Forget();
    }

    private async UniTaskVoid OpenAsync()
    {
        gameOverView.BgActive(false);
        await FadeOpen(FadeTime, timeStop: true, playSound: false);
        gameOverView.BgActive(true);
    }

    private void Update()
    {
        if (!IsOpenComplete || isClosing || !input.Submit)
            return;

        isClosing = true;
        CloseAsync().Forget();
    }

    private async UniTaskVoid CloseAsync()
    {
        await FadeClose(FadeTime, playSound: true);
        onReplay?.Invoke();
    }
}
