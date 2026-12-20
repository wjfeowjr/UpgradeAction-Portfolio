// 캐릭터 창 (게임 중 캐릭터 정보 키). 시간을 멈추고 확대되며 열린다.
// 첫 페이지(능력치)에서 스킬 / 특성 · 유물 · 아이템 페이지로 들어가고, 뒤로 하면 첫 페이지로 돌아온다.
// Q / E 로 보고 있는 캐릭터를 바꾼다 (유물 · 아이템 페이지는 그 페이지가 직접 처리한다 - 원본과 같다).

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public enum ECharacterPage
{
    Character,
    Skill, // 스킬 / 특성
    Relic,
    Item,
}

public class CharacterPopup : PopupBase
{
    private const float FrameScale = 1.05f;
    private static readonly int[] TitleTalks = { 30040, 30072, 30022, 30064 }; // ECharacterPage 순서
    private static readonly string[] CharacterOrder = { BerserkerIds.Character, GunnerIds.Character, FighterIds.Character };

    [SerializeField] private CharacterInfoView characterView;
    [SerializeField] private SkillView skillView;
    [SerializeField] private RelicView relicView;
    [SerializeField] private ItemView itemView;

    [SerializeField] private TMP_Text popupText;
    [SerializeField] private TMP_Text selectText;
    [SerializeField] private TMP_Text dotText;
    [SerializeField] private TMP_Text backText;
    [SerializeField] private TMP_Text leftKeyText;
    [SerializeField] private TMP_Text rightKeyText;

    [SerializeField] private GameObject[] playerObjects;      // 캐릭터 그림 · 이름표 (아이템 페이지에서는 숨긴다)
    [SerializeField] private GameObject berserkerObject;
    [SerializeField] private GameObject gunnerObject;
    [SerializeField] private GameObject fighterObject;
    [SerializeField] private GameObject[] playerOrderObjects; // Q / E 안내 (혼자면 숨긴다)

    [SerializeField] private ExpansionUiObject berserkerFrame;
    [SerializeField] private ExpansionUiObject gunnerFrame;
    [SerializeField] private ExpansionUiObject fighterFrame;

    private IKeyBindingService keyBindings;
    private GameTables tables;
    private CharacterPageView[] pages;
    private readonly List<Player> members = new List<Player>();
    private UISpriteSource sprites;
    private ECharacterPage page;
    private int memberIndex;
    private Action closed;

    protected override void Awake()
    {
        base.Awake();
        keyBindings = Services.Get<IKeyBindingService>();
        tables = Services.Get<GameTables>();
        pages = new CharacterPageView[] { characterView, skillView, relicView, itemView };

        characterView.Bind(Show, Close);
        relicView.BindCharacterChange(ChangeCharacter);
        foreach (var view in pages)
        {
            if (view != characterView)
                view.Bind(() => Show(ECharacterPage.Character));
            view.CanInput = () => IsOpenComplete;
        }
    }

    private void OnEnable()
    {
        localization.LanguageChanged += RefreshTexts;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        localization.LanguageChanged -= RefreshTexts;
    }

    // party: 파티 구성원, current: 처음 보여 줄 캐릭터
    public void Open(IReadOnlyList<Player> party, Player current, UISpriteSource spriteSource, Action onClosed)
    {
        sprites = spriteSource;
        closed = onClosed;

        // 교체 순서와 상관없이 늘 같은 순서로 넘겨 본다
        members.Clear();
        foreach (string id in CharacterOrder)
        {
            foreach (var member in party)
            {
                if (member && member.PlayerId == id)
                    members.Add(member);
            }
        }
        memberIndex = Mathf.Max(0, members.IndexOf(current));

        gameObject.SetActive(true);
        Show(ECharacterPage.Character);
        characterView.ResetCursor();
        RefreshTexts();
        ExpansionOpen(timeStop: true).Forget();
    }

    private void Update()
    {
        if (!IsOpenComplete || page is ECharacterPage.Relic or ECharacterPage.Item)
            return;

        if (input.PrevCharacter)
            ChangeCharacter(-1);
        if (input.NextCharacter)
            ChangeCharacter(1);
    }

    private void ChangeCharacter(int dir)
    {
        if (members.Count <= 1)
            return;

        memberIndex = (memberIndex + dir + members.Count) % members.Count;
        RefreshCharacter();
        sound.Play(UISounds.Move);
    }

    private void Show(ECharacterPage next)
    {
        page = next;
        for (int i = 0; i < pages.Length; i++)
            pages[i].gameObject.SetActive(i == (int)page);

        foreach (var playerObject in playerObjects)
            playerObject.SetActive(page != ECharacterPage.Item);

        popupText.text = localization.GetTalk(TitleTalks[(int)page]);
    }

    private void Close()
    {
        if (!IsOpenComplete)
            return;

        CloseAsync().Forget();
    }

    private async UniTaskVoid CloseAsync()
    {
        await ReductionClose();
        closed?.Invoke();
    }

    private void RefreshTexts()
    {
        popupText.text = localization.GetTalk(TitleTalks[(int)page]);
        selectText.text = string.Format(localization.GetTalk(30103), KeyNames.Keyboard(keyBindings, InputNames.Submit));
        backText.text = string.Format(localization.GetTalk(30104), KeyNames.Keyboard(keyBindings, InputNames.Cancel));
        leftKeyText.text = KeyNames.Keyboard(keyBindings, InputNames.ChangeCharacterLeft);
        rightKeyText.text = KeyNames.Keyboard(keyBindings, InputNames.ChangeCharacterRight);

        berserkerFrame.SetText(CharacterName(BerserkerIds.Character));
        gunnerFrame.SetText(CharacterName(GunnerIds.Character));
        fighterFrame.SetText(CharacterName(FighterIds.Character));

        RefreshCharacter();
    }

    private string CharacterName(string id)
    {
        var data = tables.GetPlayer(id);
        return data != null ? localization.GetTalk(data.talk) : id;
    }

    // 보고 있는 캐릭터를 이름표 · 그림 · 모든 페이지에 반영한다
    private void RefreshCharacter()
    {
        if (members.Count == 0)
            return;

        var current = members[memberIndex];
        RefreshFrame(berserkerFrame, berserkerObject, BerserkerIds.Character, current);
        RefreshFrame(gunnerFrame, gunnerObject, GunnerIds.Character, current);
        RefreshFrame(fighterFrame, fighterObject, FighterIds.Character, current);

        foreach (var orderObject in playerOrderObjects)
            orderObject.SetActive(members.Count > 1);

        foreach (var view in pages)
            view.Show(current, sprites);
    }

    private void RefreshFrame(ExpansionUiObject frame, GameObject portrait, string id, Player current)
    {
        bool inParty = members.Exists(member => member.PlayerId == id);
        bool selected = current.PlayerId == id;

        frame.gameObject.SetActive(inParty);
        frame.SelectObjectActive(selected);
        if (selected)
            frame.Expansion(FrameScale);
        else
            frame.Reduction();
        portrait.SetActive(selected);
    }
}
