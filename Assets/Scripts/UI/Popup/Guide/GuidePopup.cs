// 가이드 (조작 · 기능 설명). 페이드로 열리고 취소 키로 닫는다.
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class GuidePopup : PopupBase
{
    private const int TalkClose = 30102;
    private const float FadeTime = 0.25f;

    [SerializeField] private PopupGuideView guideView;

    private Action onClosed;
    private bool isClosing;

    public void Open(string title, string message, IReadOnlyList<string> images, Action closed)
    {
        // 꺼져 있던 팝업은 켜야 Awake 가 돌아 서비스를 받는다
        gameObject.SetActive(true);
        onClosed = closed;
        isClosing = false;
        guideView.SetModel(title, message, images,
            string.Format(localization.GetTalk(TalkClose), KeyInput.Name(InputNames.Cancel)));
        FadeOpen(FadeTime, timeStop: true, playSound: true).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete || isClosing || !input.Cancel)
            return;

        isClosing = true;
        CloseAsync().Forget();
    }

    // 닫힘 연출이 끝난 뒤에 알린다 (닫는 도중 취소 키 연타로 일시정지가 함께 뜨지 않게)
    private async UniTaskVoid CloseAsync()
    {
        await FadeClose(FadeTime, playSound: false);
        onClosed?.Invoke();
    }
}
