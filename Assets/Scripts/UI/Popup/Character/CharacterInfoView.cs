// 캐릭터 창 첫 페이지: 능력치와 하위 페이지 고르기 (스킬 / 특성 · 유물 · 아이템)

using System;
using System.Globalization;
using TMPro;
using UnityEngine;

public class CharacterInfoView : CharacterPageView
{
    private const int TalkStatNameStart = 50100; // 체력 · 공격력 · 방어력 · 이동 속도 · 공격 속도 · 치명타 확률 · 치명타 피해
    private static readonly int[] ChoiceTalks = { 30072, 30059, 30064 };
    private static readonly ECharacterPage[] ChoicePages =
    {
        ECharacterPage.Skill, ECharacterPage.Relic, ECharacterPage.Item,
    };

    [SerializeField] private TMP_Text selectKeyUpText;
    [SerializeField] private TMP_Text selectKeyDownText;
    [SerializeField] private TMP_Text curPlayerText;
    [SerializeField] private TMP_Text[] statNameTexts;
    [SerializeField] private TMP_Text[] statTexts;
    [SerializeField] private ChoiceFrameUI[] choiceFrameObjects;

    private IKeyBindingService keyBindings;
    private GameTables tables;
    private MenuCursor cursor;
    private Action<ECharacterPage> open;

    // 이 페이지에서 취소하면 창이 닫힌다 (닫힘 연출음만 난다)
    protected override bool BackSound => false;

    public void Bind(Action<ECharacterPage> onOpen, Action onClose)
    {
        open = onOpen;
        Bind(onClose);
    }

    protected override void Awake()
    {
        base.Awake();
        keyBindings = Services.Get<IKeyBindingService>();
        tables = Services.Get<GameTables>();
        cursor = new MenuCursor(choiceFrameObjects);
    }

    public void ResetCursor() => cursor.Set(0);

    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Refresh();
    }

    protected override void HandleInput()
    {
        HandleList(cursor, null, Submit);
    }

    // 원본은 이때 '뒤로' 소리를 냈다
    private void Submit()
    {
        sound.Play(UISounds.Cancel);
        open?.Invoke(ChoicePages[cursor.Index]);
    }

    protected override void RefreshTexts()
    {
        selectKeyUpText.text = KeyNames.Keyboard(keyBindings, InputNames.MoveUp);
        selectKeyDownText.text = KeyNames.Keyboard(keyBindings, InputNames.MoveDown);

        string submitKey = KeyNames.Keyboard(keyBindings, InputNames.Submit);
        for (int i = 0; i < choiceFrameObjects.Length && i < ChoiceTalks.Length; i++)
        {
            choiceFrameObjects[i].SetText(Talk(ChoiceTalks[i]));
            choiceFrameObjects[i].SetKey(submitKey);
        }

        if (!player)
            return;

        curPlayerText.text = Talk(tables.GetPlayer(player.PlayerId).talk);
        for (int i = 0; i < statNameTexts.Length; i++)
            statNameTexts[i].text = Talk(TalkStatNameStart + i);

        var stat = player.Stats.Current;
        SetStat(0, $"{stat.hp} / {stat.maxHp}");
        SetStat(1, stat.power.ToString());
        SetStat(2, stat.defence.ToString());
        SetStat(3, stat.moveSpeed.ToString(CultureInfo.InvariantCulture));
        SetStat(4, stat.attackSpeed.ToString(CultureInfo.InvariantCulture));
        SetStat(5, $"{stat.criticalChance}%");
        SetStat(6, $"{stat.criticalDamage}%");
    }

    private void SetStat(int index, string value)
    {
        if (index < statTexts.Length)
            statTexts[index].text = value;
    }
}
