// 상점 팝업. 시간을 멈추고 확대되며 열린다.
// ↑↓ 로 상품을 고르고, 결정 키로 구매 확인(예/아니오 · 가격 표시)을 띄운다. 취소 키로 닫는다.
// - 품절(이미 가진 유물)이면 경고만 띄운다.
// - 예: 골드가 모자라면 경고, 아니면 골드를 내고 유물을 얻은 뒤 저장한다.

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StorePopup : PopupBase
{
    private const string GoldSprite = "Gold";
    private const string BuySound = "ProductMailDelivery";

    private const int TalkSoldOut = 30211;
    private const int TalkNotEnoughGold = 30212;
    private const int TalkBought = 30216;
    private const int TalkConfirm = 41001; // {0} 을(를) 구매할까?

    [SerializeField] private StoreView storeView;

    private IPopupService popups;
    private IWallet wallet;
    private IRelicInventory relics;
    private ISaveService saves;
    private UISpriteSource sprites;
    private Action closed;
    private bool confirming;

    protected override void Awake()
    {
        base.Awake();
        popups = Services.Get<IPopupService>();
        wallet = Services.Get<IWallet>();
        relics = Services.Get<IRelicInventory>();
        saves = Services.Get<ISaveService>();
    }

    private void OnEnable()
    {
        localization.LanguageChanged += storeView.Refresh;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        localization.LanguageChanged -= storeView.Refresh;
    }

    public void Open(string storeId, UISpriteSource spriteSource, Action onClosed)
    {
        sprites = spriteSource;
        closed = onClosed;
        confirming = false;
        gameObject.SetActive(true);
        storeView.Open(storeId, sprites);
        ExpansionOpen(timeStop: true).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete || confirming || storeView.Count == 0 && !input.Cancel)
            return;

        if (input.Up)
        {
            storeView.Move(-1);
            sound.Play(UISounds.Move);
        }
        else if (input.Down)
        {
            storeView.Move(1);
            sound.Play(UISounds.Move);
        }
        else if (input.Submit)
        {
            Confirm();
        }
        else if (input.Cancel)
        {
            CloseAsync().Forget();
        }
    }

    private void Confirm()
    {
        var item = storeView.Current;
        if (item == null)
            return;

        if (storeView.IsSoldOut(item))
        {
            sound.Play(UISounds.Select);
            popups.Warn(localization.GetTalk(TalkSoldOut));
            return;
        }

        var data = Services.Get<GameTables>().GetItem(item.id);
        string itemName = data != null ? localization.GetTalk(data.name) : item.id;

        confirming = true;
        popups.Select(string.Format(localization.GetTalk(TalkConfirm), itemName),
            onYes: () =>
            {
                Buy(item);
                confirming = false;
            },
            onNo: () =>
            {
                sound.Play(UISounds.Cancel);
                confirming = false;
            },
            goods: sprites.Get(GoldSprite), cost: item.cost);
    }

    private void Buy(StoreItemData item)
    {
        if (!wallet.TrySpend(item.cost))
        {
            sound.Play(UISounds.Select);
            popups.Warn(localization.GetTalk(TalkNotEnoughGold));
            return;
        }

        relics.Acquire(item.id);
        sound.Play(BuySound);
        popups.Warn(localization.GetTalk(TalkBought));
        if (saves.Current != null)
            saves.Save();
        storeView.Refresh();
    }

    private async UniTaskVoid CloseAsync()
    {
        await ReductionClose();
        closed?.Invoke();
    }
}
