// 인게임 HUD 의 Presenter 들을 만들고 정리한다
// 판단은 영역별 Presenter 가 한다. 여기서는 조립과 Tick 전달만 한다.
//   PlayerStatusPresenter : 얼굴 · 체력 · 실드 · 자원
//   HudSkillPresenter     : 스킬 · 교체 · 포션 칸
//   ComboPresenter        : 콤보
//   BossHpPresenter       : 보스 체력 · 무력화
//   NoticePresenter       : 골드 · 획득 알림 · 지역명

using System;
using System.Collections.Generic;

public class HudPresenter : IDisposable
{
    private readonly HudSkillPresenter skills;
    private readonly List<IDisposable> parts = new List<IDisposable>();

    public HudPresenter(UI_Interface ui, HudContext context)
    {
        skills = new HudSkillPresenter(ui, context.Party, context.Progression, context.Keys, context.Sprites);

        parts.Add(new PlayerStatusPresenter(ui, context.Party, context.Sprites, context.ResourceSprites));
        parts.Add(skills);
        parts.Add(new WaitCharacterPresenter(ui.WaitCharacter, context.Party, context.Sprites));
        parts.Add(new ComboPresenter(ui.ComboView, context.Combo));
        parts.Add(new BossHpPresenter(ui.BossHpView, context.Boss));
        parts.Add(new NoticePresenter(ui, context.Gold, context.Wallet.Gold, context.Pickup, context.Place, context.Sound, context.Sprites));
    }

    // 매 프레임 (쿨타임 표시)
    public void Tick()
    {
        skills.Tick();
    }

    public void Dispose()
    {
        foreach (var part in parts)
            part.Dispose();
        parts.Clear();
    }
}

// HUD 가 구독하거나 읽는 것들. UICanvas 가 채워 넘긴다.
public class HudContext
{
    public IPlayerParty Party;
    public ISkillProgression Progression;
    public IKeyBindingService Keys;
    public IComboCounter Combo;
    public IBossHealthEvents Boss;
    public IGoldEvents Gold;
    public IWallet Wallet;
    public IPickupEvents Pickup;
    public IPlaceEvents Place;
    public ISoundPlayer Sound;
    public UISpriteSource Sprites;
    public IReadOnlyDictionary<string, UnityEngine.Sprite> ResourceSprites; // 캐릭터 id → 자원 게이지 이미지
}
