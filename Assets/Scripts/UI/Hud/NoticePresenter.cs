// 골드 · 획득 알림 · 지역명 (각 채널 → View)
// 획득 알림의 아이콘은 id 를 이름으로 UIAtlas 에서 찾는다.

using System;

public class NoticePresenter : IDisposable
{
    private readonly UI_Interface ui;
    private readonly IGoldEvents gold;
    private readonly IPickupEvents pickup;
    private readonly IPlaceEvents place;
    private readonly UISpriteSource sprites;

    public NoticePresenter(UI_Interface ui, IGoldEvents gold, int currentGold, IPickupEvents pickup, IPlaceEvents place,
                           ISoundPlayer sound, UISpriteSource sprites)
    {
        this.ui = ui;
        this.gold = gold;
        this.pickup = pickup;
        this.place = place;
        this.sprites = sprites;

        ui.ObjectInfoView.Init(sound);
        ui.ObjectInfoView.HideImmediate();
        ui.PlaceNameView.Init(sound);
        ui.PlaceNameView.HideImmediate();

        ui.GoodsView.SetGold(currentGold);
        gold.GoldChanged += ui.GoodsView.SetGold;
        pickup.Acquired += OnAcquired;
        place.Entered += ui.PlaceNameView.Show;
    }

    public void Dispose()
    {
        gold.GoldChanged -= ui.GoodsView.SetGold;
        pickup.Acquired -= OnAcquired;
        place.Entered -= ui.PlaceNameView.Show;
    }

    private void OnAcquired(string id, string displayName, int count)
    {
        ui.ObjectInfoView.Show(sprites.Get(id), displayName, count);
    }
}
