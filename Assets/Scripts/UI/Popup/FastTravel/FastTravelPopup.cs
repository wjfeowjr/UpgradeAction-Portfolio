// 빠른 이동 (세이브 포인트 · 포탈). 위아래로 고르면 미니맵 카메라가 그곳으로 가고, 결정하면 닫힌 뒤 이동한다.
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class FastTravelPopup : PopupBase
{
    private const int TalkMove = 30110;
    private const int TalkSelect = 30103;
    private const int TalkCancel = 30102;
    private const float FadeTime = 0.1f;

    [SerializeField] private PopupFastTravelView fastTravelView;

    private PopupFastTravelPresenter presenter;
    private bool isClosing;

    // model 의 selectAction · closeAction 은 팝업이 닫힌 뒤에 불린다
    public void Open(PopupFastTravelModel model)
    {
        // 꺼져 있던 팝업은 켜야 Awake 가 돌아 서비스를 받는다
        gameObject.SetActive(true);
        isClosing = false;
        var onSelect = model.selectAction;
        var onCancel = model.closeAction;
        model.moveText = string.Format(localization.GetTalk(TalkMove), KeyInput.Name(InputNames.MoveUp), KeyInput.Name(InputNames.MoveDown));
        model.selectText = string.Format(localization.GetTalk(TalkSelect), KeyInput.Name(InputNames.Submit));
        model.cancelText = string.Format(localization.GetTalk(TalkCancel), KeyInput.Name(InputNames.Cancel));
        model.selectAction = index => Close(() => onSelect?.Invoke(index));
        model.closeAction = () => Close(onCancel);

        presenter = fastTravelView.Bind(model);
        presenter.SetFastTravelText();
        // 시작 위치(현재 방)로 카메라 이동 및 목록 · 선택 상태 초기화
        presenter.Open();
        FadeOpen(FadeTime, timeStop: true, playSound: false).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete || isClosing || presenter == null)
            return;

        if (input.Up)
            presenter.MoveUp();
        else if (input.Down)
            presenter.MoveDown();

        if (input.Submit)
            presenter.Confirm();
        else if (input.Cancel)
            presenter.Cancel();
    }

    private void Close(Action after)
    {
        if (isClosing)
            return;
        isClosing = true;
        CloseAsync(after).Forget();
    }

    private async UniTaskVoid CloseAsync(Action after)
    {
        await FadeClose(FadeTime, playSound: false);
        after?.Invoke();
    }
}
