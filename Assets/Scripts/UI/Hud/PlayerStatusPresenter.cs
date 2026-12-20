// 현재 캐릭터의 얼굴 · 체력 · 실드 · 자원
// 캐릭터가 바뀌면 다시 묶고, 체력 · 자원 이벤트를 받아 갱신한다.
// 체력이 줄면 잔상 연출, 늘거나 그대로면 즉시 고정 (실드 변화 포함).

using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStatusPresenter : IDisposable
{
    private readonly UI_Interface ui;
    private readonly IPlayerParty party;
    private readonly UISpriteSource sprites;
    private readonly IReadOnlyDictionary<string, Sprite> resourceSprites; // 캐릭터 id → 자원 게이지 이미지

    private Player player;
    private int lastHp;

    public PlayerStatusPresenter(UI_Interface ui, IPlayerParty party, UISpriteSource sprites,
                                 IReadOnlyDictionary<string, Sprite> resourceSprites)
    {
        this.ui = ui;
        this.party = party;
        this.sprites = sprites;
        this.resourceSprites = resourceSprites;

        party.CurrentChanged += OnCurrentChanged;
        if (party.Current)
            Bind(party.Current);
    }

    public void Dispose()
    {
        Unbind();
        party.CurrentChanged -= OnCurrentChanged;
    }

    private void OnCurrentChanged(Player previous, Player current) => Bind(current);

    private void Bind(Player current)
    {
        Unbind();
        player = current;
        if (!player)
            return;

        player.HealthChanged += OnHealthChanged;
        player.ResourceChanged += OnResourceChanged;

        var stat = player.Stats.Current;
        lastHp = stat.hp;
        ui.CharacterFaceView.SetFace(sprites.Face(player.PlayerId));
        ui.HpView.SetHp(stat.hp, stat.shield, stat.maxHp);
        DrawResource();
    }

    private void Unbind()
    {
        if (!player)
            return;

        player.HealthChanged -= OnHealthChanged;
        player.ResourceChanged -= OnResourceChanged;
        player = null;
    }

    private void OnHealthChanged()
    {
        var stat = player.Stats.Current;
        if (stat.hp < lastHp)
            ui.HpView.HpReduce(stat.hp, stat.shield, stat.maxHp);
        else
            ui.HpView.SetHp(stat.hp, stat.shield, stat.maxHp);

        lastHp = stat.hp;
    }

    private void OnResourceChanged() => DrawResource();

    private void DrawResource()
    {
        var resource = player.Resource;
        resourceSprites.TryGetValue(player.PlayerId, out var gaugeSprite);
        ui.HpView.SetResource(resource.Current, resource.Max, gaugeSprite);
    }
}
