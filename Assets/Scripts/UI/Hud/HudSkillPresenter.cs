// 스킬 칸들 (대시 · 스킬 1~4 · 교체 · 포션) 을 현재 캐릭터에 맞춰 그린다
// 캐릭터 교체 · 동료 합류 · 스킬 습득 · 키 설정 변경 · 포션 개수 변경 때 다시 그리고, 쿨타임은 매 프레임 Tick 에서 갱신한다.
// 교체 칸에는 다음에 나올 캐릭터의 얼굴이 보인다. 동료가 없으면 숨긴다.
// 포션 칸은 포션이 1개 이상일 때만 보인다.

using System;
using System.Collections.Generic;

public class HudSkillPresenter : IDisposable
{
    // UI_Interface.SkillViews 의 [0] 은 대시, [1~4] 는 스킬 1~4 (InputNames.SkillSlots 순서)
    private const int DashSlot = 0;

    private readonly UI_Interface ui;
    private readonly IPlayerParty party;
    private readonly ISkillProgression progression;
    private readonly IKeyBindingService keys;
    private readonly UISpriteSource sprites;

    // 칸마다 지금 보여 주는 스킬 상태 (교체 시 쿨타임 객체가 바뀌므로 상태를 들고 매번 읽는다)
    private readonly List<(UISkillView view, PlayerSkillState state)> slots = new List<(UISkillView, PlayerSkillState)>();
    private Player player;

    public HudSkillPresenter(UI_Interface ui, IPlayerParty party, ISkillProgression progression, IKeyBindingService keys, UISpriteSource sprites)
    {
        this.ui = ui;
        this.party = party;
        this.progression = progression;
        this.keys = keys;
        this.sprites = sprites;

        party.CurrentChanged += OnCurrentChanged;
        party.MemberAdded += OnMemberAdded;
        progression.Changed += Refresh;
        keys.BindingsChanged += Refresh;
        if (party.Current)
            Bind(party.Current);
    }

    public void Dispose()
    {
        Unbind();
        party.CurrentChanged -= OnCurrentChanged;
        party.MemberAdded -= OnMemberAdded;
        progression.Changed -= Refresh;
        keys.BindingsChanged -= Refresh;
    }

    public void Tick()
    {
        foreach (var (view, state) in slots)
        {
            var c = state.cooldown;
            view.UpdateCoolTime(new CooldownDisplay(c.coolTime, c.current, c.isStack, c.stackCoolTime, c.stackCurrent, c.stack));
        }
    }

    private void OnCurrentChanged(Player previous, Player current) => Bind(current);
    private void OnMemberAdded(Player member) => Refresh();

    private void Bind(Player current)
    {
        Unbind();
        player = current;
        if (player)
            player.PotionCountChanged += Refresh;
        Refresh();
    }

    private void Unbind()
    {
        if (player)
            player.PotionCountChanged -= Refresh;
        player = null;
    }

    private void Refresh()
    {
        slots.Clear();
        if (!player)
            return;

        var views = ui.SkillViews;
        if (views.Count > DashSlot)
            BindSlot(views[DashSlot], InputNames.Dash, player.DashSkillId);

        var equipped = player.SkillSlots;
        for (int i = 0; i < InputNames.SkillSlots.Length; i++)
        {
            int viewIndex = i + 1;
            if (viewIndex >= views.Count)
                break;

            string skillId = i < equipped.Count ? equipped[i] : null;
            BindSlot(views[viewIndex], InputNames.SkillSlots[i], skillId);
        }

        BindChange();
        BindPotion();
    }

    private void BindSlot(UISkillView view, string actionName, string skillId)
    {
        var state = string.IsNullOrEmpty(skillId) ? null : player.SkillBook.Get(skillId);
        if (state == null)
        {
            view.SetSkill(KeyName(actionName), null, null, false);
            return;
        }

        view.SetSkill(KeyName(actionName), skillId, sprites.Get(skillId), state.cooldown.isStack);
        slots.Add((view, state));
    }

    private void BindChange()
    {
        var view = ui.ChangeSkillView;
        var state = player.SkillBook.Get(Player.ChangeSkillId);
        bool hasPartner = party.Order.Count > 1 && state != null;

        view.gameObject.SetActive(hasPartner);
        if (!hasPartner)
            return;

        var next = party.Order[1];
        view.SetSkill(KeyName(InputNames.ChangeCharacter), Player.ChangeSkillId, sprites.Face(next.PlayerId), state.cooldown.isStack);
        slots.Add((view, state));
    }

    private void BindPotion()
    {
        var view = ui.PotionSkillView;
        var state = player.SkillBook.Get(Player.PotionSkillId);
        bool hasPotion = player.PotionCount > 0 && state != null;

        view.gameObject.SetActive(hasPotion);
        if (!hasPotion)
            return;

        view.SetSkill(KeyName(InputNames.Potion), Player.PotionSkillId, sprites.Get(Player.PotionSkillId),
            state.cooldown.isStack, keepStackText: true);
        slots.Add((view, state));
    }

    private string KeyName(string actionName)
    {
        int index = keys.FindBindingIndex(actionName, InputNames.KeyboardScheme);
        return index < 0 ? string.Empty : keys.GetDisplayString(actionName, index);
    }
}
