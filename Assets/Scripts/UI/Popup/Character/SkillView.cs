// 캐릭터 창 [스킬 / 특성] 페이지: 스킬 목록 · 스킬 설명 · 특성 · 고유 패시브를 한 화면에서 본다
// 1) 스킬 고르기(위아래): 오른쪽 위에 스킬 설명, 아래에 그 스킬의 특성 칸이 함께 보인다.
// 2) 결정 → 특성 고르기(좌우): 설명 자리가 특성 설명으로 바뀌고, 결정하면 바로 배우거나(포인트 소모) 판다(환급).
// 3) 복사 키(C) → 슬롯 고르기(좌우): 고른 스킬을 스킬 1~4 중 한 칸으로 옮긴다. 그 칸의 스킬과는 자리를 바꾼다.
//    가진 스킬(대시 제외)만 옮길 수 있다. 슬롯 표시는 HUD 의 SkillLayout 을 복사한 SkillSlotLayout 이 한다.
// 가진 스킬은 아이콘 · 쿨타임 · 설명을, 없는 스킬은 잠금으로 보여 준다. 대시는 특성이 없다.
// 잠긴 특성은 "???" 로 보이고, 포인트가 모자라거나 잠긴 특성이면 경고 문구를 띄운다.
// 바꾼 것이 있으면 페이지를 나갈 때 저장한다.

using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillView : CharacterPageView
{
    private const float SkillSelectedScale = 1.05f;
    private const float AttributeSelectedScale = 1.1f;
    private const string SuperArmor = "SuperArmor";
    private const string CritPercentStat = "CritPercent";

    private const int TalkLockedName = 60000;
    private const int TalkLockedExplain = 70000;
    private const int TalkCoolTime = 30107;
    private const int TalkStack = 30108;
    private const int TalkSuperArmor = 30109;
    private const int TalkPassiveName = 30113;
    private const int TalkCritPercent = 50105;
    private const int TalkActive = 30006;
    private const int TalkInactive = 30007;
    private const int TalkBuy = 30008;
    private const int TalkSell = 30009;
    private const int TalkNotEnoughPoint = 30202;
    private const int TalkLockedWarning = 30213;
    private const int TalkLockedAttributeName = 81000;
    private const int TalkLockedAttributeExplain = 91000;
    private const int TalkNoAttribute = 30073;
    private const int TalkSlotChange = 30114;

    private enum EStep
    {
        SkillSelect,
        AttributeSelect,
        SlotSelect,
    }

    [Header("Skill Texts")]
    [SerializeField] private TMP_Text skillName;
    [SerializeField] private TMP_Text skillExplain;
    [SerializeField] private TMP_Text skillCoolTime;
    [SerializeField] private TMP_Text skillStack;
    [SerializeField] private TMP_Text skillArmor;
    [SerializeField] private TMP_Text passiveName;
    [SerializeField] private TMP_Text passiveExplain;

    [Header("Skill Image")]
    [SerializeField] private Image currentSkillImage;
    [SerializeField] private Image passiveImage;

    [Header("Skill Object")]
    [SerializeField] private GameObject skillDetailObject; // 스킬 설명 (특성 고르기 중에는 특성 설명으로 바뀐다)
    [SerializeField] private GameObject skillObject;
    [SerializeField] private GameObject lockObject;

    [Header("Attribute Texts")]
    [SerializeField] private TMP_Text leftPoint;
    [SerializeField] private TMP_Text attributeNameText;
    [SerializeField] private TMP_Text attributeExplainText;
    [SerializeField] private TMP_Text noHaveSkillText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text activeText;
    [SerializeField] private TMP_Text disActiveText;

    [Header("Attribute Objects")]
    [SerializeField] private GameObject explainObject;
    [SerializeField] private GameObject activeObject;
    [SerializeField] private GameObject disActiveObject;
    [SerializeField] private GameObject attributeBarObject; // 스킬 설명과 특성 칸 사이의 줄 (배우지 않은 스킬은 숨긴다)
    [SerializeField] private GameObject attributeInfoObject;
    [SerializeField] private GameObject attributeLockObject;
    [SerializeField] private GameObject[] infoObjects;

    [SerializeField] private GameObject buyButton;
    [SerializeField] private GameObject sellButton;
    [SerializeField] private TMP_Text buyText;
    [SerializeField] private TMP_Text sellText;
    [SerializeField] private TMP_Text[] enterTexts;

    [Header("Frames")]
    [SerializeField] private AttributeFrame_Skill[] skillArray;
    [SerializeField] private AttributeFrame_Attribute[] attributeArray; // 한 줄 (좌우로 고른다)

    [Header("Skill Slots")]
    [SerializeField] private GameObject slotAreaObject; // 슬롯 변경 문구 + 슬롯 칸 (옮길 수 없는 스킬이면 숨긴다)
    [SerializeField] private SkillSlotLayout slotLayout;
    [SerializeField] private TMP_Text slotGuideText; // "슬롯 변경: C"

    private GameTables tables;
    private SkillAttributeCatalog catalog;
    private ISkillProgression progression;
    private IKeyBindingService keyBindings;
    private IPopupService popups;
    private ISaveService saves;

    private readonly List<SkillData> skills = new List<SkillData>();
    private readonly List<SkillAttributeInfo> slots = new List<SkillAttributeInfo>();
    private MenuCursor cursor;
    private int attributeIndex;
    private int slotIndex;
    private EStep step;
    private bool changed;

    private SkillData CurrentSkill => skills.Count > 0 ? skills[cursor.Index] : null;
    private SkillAttributeInfo CurrentAttribute => attributeIndex < slots.Count ? slots[attributeIndex] : null;

    protected override void Awake()
    {
        base.Awake();
        tables = Services.Get<GameTables>();
        catalog = Services.Get<SkillAttributeCatalog>();
        progression = Services.Get<ISkillProgression>();
        keyBindings = Services.Get<IKeyBindingService>();
        popups = Services.Get<IPopupService>();
        saves = Services.Get<ISaveService>();
        cursor = new MenuCursor(skillArray, SkillSelectedScale);
    }

    protected override void OnEnable()
    {
        changed = false;
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (changed && saves.Current != null)
            saves.Save();
        changed = false;
    }

    protected override void HandleInput()
    {
        switch (step)
        {
            case EStep.SkillSelect:
                HandleSkillSelect();
                break;
            case EStep.AttributeSelect:
                HandleAttributeSelect();
                break;
            case EStep.SlotSelect:
                HandleSlotSelect();
                break;
        }
    }

    #region 1) 스킬 고르기

    private void HandleSkillSelect()
    {
        if (skills.Count == 0)
        {
            if (input.Cancel)
                Back();
            return;
        }

        if (input.Up)
        {
            SelectSkill(cursor.Index - 1);
            PlayMove();
        }
        else if (input.Down)
        {
            SelectSkill(cursor.Index + 1);
            PlayMove();
        }
        else if (input.Submit)
        {
            EnterAttributeSelect();
        }
        else if (input.Copy)
        {
            EnterSlotSelect();
        }
        else if (input.Cancel)
        {
            Back();
        }
    }

    // Skill.json 에서 이 캐릭터의 대시 · 스킬 (표에 적힌 순서)
    private void CollectSkills()
    {
        skills.Clear();
        foreach (var skill in tables.Skills)
        {
            if (skill.caster == player.PlayerId && skill.type is SkillTypes.Dash or SkillTypes.Skill && skills.Count < skillArray.Length)
                skills.Add(skill);
        }

        for (int i = 0; i < skillArray.Length; i++)
        {
            bool shown = i < skills.Count;
            skillArray[i].gameObject.SetActive(shown);
            if (shown)
                skillArray[i].SetData(Owns(skills[i]), sprites.Get(skills[i].id), Talk(skills[i].talk));
        }
    }

    private bool Owns(SkillData skill) => progression.OwnsSkill(player.PlayerId, skill.id);

    // 목록 끝에서 반대쪽 끝으로 넘어간다
    private void SelectSkill(int index)
    {
        if (skills.Count == 0)
        {
            slotAreaObject.SetActive(false);
            return;
        }

        cursor.Set((index % skills.Count + skills.Count) % skills.Count);
        ShowSkillDetail(CurrentSkill);
        BuildSlots();

        // 슬롯을 옮길 수 없는 스킬(대시 · 배우지 않은 스킬)이면 슬롯 변경 문구와 슬롯 칸을 숨긴다
        slotAreaObject.SetActive(progression.CanEquip(player.PlayerId, CurrentSkill.id));
    }

    #endregion

    #region 2) 특성 고르기 · 사고팔기

    // 배운 스킬에 특성이 있을 때만 들어간다
    private void EnterAttributeSelect()
    {
        if (slots.Count == 0)
            return;

        PlaySelect();
        step = EStep.AttributeSelect;
        skillArray[cursor.Index].Reduction();
        skillDetailObject.SetActive(false);
        SelectAttribute(0);
    }

    private void BackToSkillSelect()
    {
        step = EStep.SkillSelect;
        explainObject.SetActive(false);
        skillDetailObject.SetActive(true);
        foreach (var frame in attributeArray)
        {
            frame.SelectObjectActive(false);
            frame.Reduction();
        }
        cursor.Refresh();
        sound.Play(UISounds.Cancel);
    }

    private void HandleAttributeSelect()
    {
        if (input.Left)
            MoveAttribute(-1);
        else if (input.Right)
            MoveAttribute(1);
        else if (input.Submit)
            BuyOrSell();
        else if (input.Cancel)
            BackToSkillSelect();
    }

    // 끝에서 반대쪽 끝으로
    private void MoveAttribute(int dir)
    {
        int count = CountShown();
        if (count <= 1)
            return;

        SelectAttribute(((attributeIndex + dir) % count + count) % count);
        PlayMove();
    }

    private void BuyOrSell()
    {
        var skill = CurrentSkill;
        var attribute = CurrentAttribute;
        if (skill == null || attribute == null)
            return;

        var position = attributeArray[attributeIndex].EffectPos;
        if (progression.HasAttribute(skill.id, attribute.Id))
        {
            if (progression.Sell(player.PlayerId, skill.id, attribute.Id))
                Applied(EPopupEffect.AttributeDown, position);
        }
        else
        {
            switch (progression.Buy(player.PlayerId, skill.id, attribute.Id))
            {
                case EAttributeChange.Done:
                    Applied(EPopupEffect.AttributeUp, position);
                    break;
                case EAttributeChange.Locked:
                    Warn(TalkLockedWarning);
                    break;
                case EAttributeChange.NotEnoughPoint:
                    Warn(TalkNotEnoughPoint);
                    break;
            }
        }

        RefreshPoint();
        BuildSlots(keepSelection: true);
        SelectAttribute(attributeIndex);
    }

    private void Applied(EPopupEffect effect, Vector3 position)
    {
        changed = true;
        popups.PlayEffect(effect, position);
    }

    private void Warn(int talk)
    {
        PlaySelect();
        popups.Warn(Talk(talk));
    }

    #endregion

    #region 3) 슬롯 고르기

    // 가진 스킬(대시 제외)만. 지금 장착된 칸부터 고른다 (장착 안 됐으면 첫 칸).
    private void EnterSlotSelect()
    {
        var skill = CurrentSkill;
        if (skill == null || !progression.CanEquip(player.PlayerId, skill.id))
            return;

        PlaySelect();
        step = EStep.SlotSelect;
        int equipped = IndexOf(player.SkillSlots, skill.id);
        SelectSlot(equipped >= 0 ? equipped : 0);
    }

    private void HandleSlotSelect()
    {
        if (input.Left)
            MoveSlot(-1);
        else if (input.Right)
            MoveSlot(1);
        else if (input.Submit)
            EquipToSlot();
        else if (input.Cancel || input.Copy)
            BackFromSlotSelect();
    }

    // 끝에서 반대쪽 끝으로
    private void MoveSlot(int dir)
    {
        int count = slotLayout.Count;
        SelectSlot(((slotIndex + dir) % count + count) % count);
        PlayMove();
    }

    private void SelectSlot(int index)
    {
        slotIndex = index;
        slotLayout.Select(index);
    }

    private void EquipToSlot()
    {
        if (progression.MoveSlot(player.PlayerId, CurrentSkill.id, slotIndex))
            changed = true;

        PlaySelect();
        RefreshSlots();
        step = EStep.SkillSelect;
        slotLayout.Select(-1);
    }

    private void BackFromSlotSelect()
    {
        step = EStep.SkillSelect;
        slotLayout.Select(-1);
        sound.Play(UISounds.Cancel);
    }

    private void RefreshSlots()
    {
        slotLayout.SetSlots(player.SkillSlots, i => KeyNames.Keyboard(keyBindings, InputNames.SkillSlots[i]), sprites.Get);
    }

    private static int IndexOf(IReadOnlyList<string> slots, string skillId)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == skillId)
                return i;
        }
        return -1;
    }

    #endregion

    #region 표시

    protected override void RefreshTexts()
    {
        activeText.text = Talk(TalkActive);
        disActiveText.text = Talk(TalkInactive);
        buyText.text = Talk(TalkBuy);
        sellText.text = Talk(TalkSell);

        string submitKey = KeyNames.Keyboard(keyBindings, InputNames.Submit);
        foreach (var enterText in enterTexts)
            enterText.text = submitKey;
        slotGuideText.text = string.Format(Talk(TalkSlotChange), KeyNames.Keyboard(keyBindings, InputNames.Copy));

        if (!player)
            return;

        // 캐릭터가 바뀌면 스킬 고르기의 첫 칸부터
        step = EStep.SkillSelect;
        explainObject.SetActive(false);
        skillDetailObject.SetActive(true);
        slotLayout.Select(-1);
        CollectSkills();
        RefreshSlots();
        RefreshPoint();
        RefreshPassive();
        SelectSkill(0);
    }

    private void RefreshPoint()
    {
        leftPoint.text = progression.GetPoint(player.PlayerId).ToString();
    }

    private void ShowSkillDetail(SkillData skill)
    {
        bool owned = Owns(skill);
        skillCoolTime.gameObject.SetActive(owned);
        skillStack.gameObject.SetActive(owned);
        skillObject.SetActive(owned);
        lockObject.SetActive(!owned);
        skillArmor.text = string.Empty;

        if (!owned)
        {
            skillName.text = Talk(TalkLockedName);
            skillExplain.text = Talk(TalkLockedExplain);
            return;
        }

        currentSkillImage.sprite = sprites.Get(skill.id);
        skillName.text = Talk(skill.talk);
        skillExplain.text = Explain(skill);
        ShowCoolTime(skill);

        if (skill.skillArmor == SuperArmor)
            skillArmor.text = Talk(TalkSuperArmor);
    }

    // 설명문의 {0} {1} ... 자리에 수치를 넣는다
    // 버프 스킬: 지속 시간, 횟수, 버프 수치들 / 디버프 공격: 디버프 시간
    private string Explain(SkillData skill)
    {
        string format = Talk(skill.explainTalk);

        if (!string.IsNullOrWhiteSpace(skill.buffName))
        {
            var values = new List<object>
            {
                skill.buffTime.ToString(CultureInfo.InvariantCulture),
                skill.buffCount.ToString(CultureInfo.InvariantCulture),
            };
            values.AddRange(skill.buffValue.Split(';'));
            return string.Format(format, values.ToArray());
        }

        var attack = tables.GetAttack(skill.id);
        if (attack != null && !string.IsNullOrWhiteSpace(attack.deBuffTime))
            return string.Format(format, attack.deBuffTime.Split(';')[0]);

        return format;
    }

    // coolTime 은 "쿨타임" 또는 "?;충전 시간;최대 충전 수"
    private void ShowCoolTime(SkillData skill)
    {
        var parts = skill.coolTime.Split(';');
        bool stacked = parts.Length > 2;
        string coolTime = stacked ? parts[1] : parts[0];

        skillCoolTime.text = string.Format(Talk(TalkCoolTime), TableParse.Float(coolTime).ToString(CultureInfo.InvariantCulture));
        skillStack.gameObject.SetActive(stacked);
        if (stacked)
            skillStack.text = string.Format(Talk(TalkStack), TableParse.Float(parts[2]).ToString(CultureInfo.InvariantCulture));
    }

    // 고른 스킬의 특성 칸을 채운다 (표에 적힌 순서). 대시는 안내 문구를, 배우지 않은 스킬은 줄 아래를 비운다.
    private void BuildSlots(bool keepSelection = false)
    {
        explainObject.SetActive(false);
        slots.Clear();

        var skill = CurrentSkill;
        bool owned = skill != null && Owns(skill);
        bool isDash = skill != null && skill.type == SkillTypes.Dash;
        if (owned && !isDash)
        {
            foreach (var info in catalog.OfSkill(skill.id))
            {
                if (slots.Count >= attributeArray.Length)
                    break;
                slots.Add(info);
            }
        }

        bool showSlots = owned && !isDash;
        attributeBarObject.SetActive(owned);
        attributeInfoObject.SetActive(showSlots);
        attributeLockObject.SetActive(owned && isDash);
        noHaveSkillText.text = Talk(TalkNoAttribute);

        for (int i = 0; i < attributeArray.Length; i++)
        {
            var frame = attributeArray[i];
            bool shown = i < slots.Count;
            frame.gameObject.SetActive(shown);
            frame.SelectObjectActive(false);
            frame.Reduction();
            if (shown)
                frame.SetData(sprites.Get(slots[i].Id), progression.HasAttribute(skill.id, slots[i].Id), progression.IsLocked(slots[i].Id));
        }

        if (!keepSelection)
            attributeIndex = 0;
    }

    private void SelectAttribute(int index)
    {
        if (!IsShown(index))
            index = 0;
        attributeIndex = index;

        for (int i = 0; i < attributeArray.Length; i++)
        {
            bool selected = i == attributeIndex && IsShown(i);
            attributeArray[i].SelectObjectActive(selected);
            if (selected)
                attributeArray[i].Expansion(AttributeSelectedScale);
            else
                attributeArray[i].Reduction();
        }

        ShowAttributeExplain(CurrentAttribute);
    }

    private void ShowAttributeExplain(SkillAttributeInfo info)
    {
        if (info == null)
            return;

        explainObject.SetActive(true);
        bool locked = progression.IsLocked(info.Id);
        foreach (var infoObject in infoObjects)
            infoObject.SetActive(!locked);

        if (locked)
        {
            attributeNameText.text = Talk(TalkLockedAttributeName);
            attributeExplainText.text = Talk(TalkLockedAttributeExplain);
            return;
        }

        attributeNameText.text = Talk(info.Talk);
        attributeExplainText.text = string.Format(Talk(info.ExplainTalk), ExplainValues(info));
        costText.text = info.Cost.ToString();

        bool active = progression.HasAttribute(CurrentSkill.id, info.Id);
        activeObject.SetActive(active);
        disActiveObject.SetActive(!active);
        buyButton.SetActive(!active);
        sellButton.SetActive(active);
    }

    // 설명문의 {0} {1} ... : 수치들, 버프 시간, 버프 수치, 오브젝트 수(2 이상) - 원본과 같은 순서
    private static object[] ExplainValues(SkillAttributeInfo info)
    {
        var values = new List<object>();
        foreach (var upgrade in info.Upgrades)
            values.Add(upgrade.upgradeValue);
        if (info.BuffTime > 0)
            values.Add(info.BuffTime);
        if (info.BuffValue > 0)
            values.Add(info.BuffValue);
        if (info.ObjectCount > 1)
            values.Add(info.ObjectCount);
        return values.ToArray();
    }

    // 캐릭터 고유 패시브 (Player.json 의 passive)
    private void RefreshPassive()
    {
        var playerData = tables.GetPlayer(player.PlayerId);
        var passive = playerData != null ? tables.GetPassive(playerData.passive) : null;
        if (passive == null)
            return;

        passiveImage.sprite = sprites.Get(passive.id);
        passiveName.text = string.Format(Talk(TalkPassiveName), Talk(passive.passiveName));
        passiveExplain.text = string.Format(Talk(passive.passiveExplain), PassiveValues(passive));
    }

    // 값이 있는 항목만 순서대로 (원본과 같은 규칙)
    private object[] PassiveValues(PassiveData passive)
    {
        var values = new List<object>();
        if (passive.valueResource > 0)
            values.Add(passive.valueResource);
        if (!string.IsNullOrWhiteSpace(passive.resourceStat))
            values.Add(passive.resourceStat == CritPercentStat ? Talk(TalkCritPercent) : passive.resourceStat);
        if (passive.resourceValue > 0)
            values.Add(passive.resourceValue);
        if (!string.IsNullOrWhiteSpace(passive.resourceUnit))
            values.Add(passive.resourceUnit);
        if (passive.getBuffResource > 0)
            values.Add(passive.getBuffResource);
        if (passive.buffTime > 0)
            values.Add(passive.buffTime);
        if (passive.buffValue > 0)
            values.Add(passive.buffValue);
        if (!string.IsNullOrWhiteSpace(passive.buffUnit))
            values.Add(passive.buffUnit);
        if (passive.penaltyValue > 0)
            values.Add(passive.penaltyValue);
        return values.ToArray();
    }

    private bool IsShown(int index) => index >= 0 && index < slots.Count && index < attributeArray.Length;

    private int CountShown() => Mathf.Min(slots.Count, attributeArray.Length);

    #endregion
}
