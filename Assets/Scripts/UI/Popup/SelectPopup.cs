// 예 / 아니오 선택창 (게임 종료, 세이브 삭제, 구매 확인 등)
// 확대되며 열리고, 좌우로 고르고 결정한다. 취소 키는 '아니오'와 같다.

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class SelectPopup : PopupBase
{
    private const int TalkYes = 30060;
    private const int TalkNo = 30061;

    [SerializeField] private SelectView selectView;

    private Action onYes;
    private Action onNo;

    public void Open(string message, Action yes, Action no, bool defaultYes, Sprite goods, int cost)
    {
        gameObject.SetActive(true);
        onYes = yes;
        onNo = no;
        selectView.SetData(message, localization.GetTalk(TalkYes), localization.GetTalk(TalkNo), goods, cost, defaultYes);
        ExpansionOpen(timeStop: false).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete)
            return;

        if (input.Left && !selectView.IsYes)
            Move(true);
        else if (input.Right && selectView.IsYes)
            Move(false);
        else if (input.Submit)
            Decide(selectView.IsYes);
        else if (input.Cancel)
            Decide(false);
    }

    private void Move(bool yes)
    {
        selectView.Choose(yes);
        sound.Play(UISounds.Move);
    }

    // 원본처럼 바로 닫고 결과를 알린다
    private void Decide(bool yes)
    {
        gameObject.SetActive(false);
        (yes ? onYes : onNo)?.Invoke();
    }
}
