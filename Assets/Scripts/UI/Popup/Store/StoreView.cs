// 상점 화면: 왼쪽 상품 목록(위아래로 고른다), 오른쪽 고른 상품의 종류 · 이름 · 설명 · 능력치 · 가격, 위쪽 보유 골드
// 품절(이미 가진 유물)은 목록 뒤로 보낸다. 목록이 칸보다 길면 한 화면씩 넘긴다.
// 입력과 구매는 StorePopup 이 한다.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoreView : MonoBehaviour
{
    private const float SelectedScale = 1.05f;
    private const string RelicType = "Relic";

    private const int TalkTitle = 30024;
    private const int TalkRelic = 30023;
    private const int TalkMove = 30110;
    private const int TalkBack = 30104;

    [SerializeField] private TMP_Text popupText;
    [SerializeField] private TMP_Text goldText;

    [SerializeField] private TMP_Text itemTypeText;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text itemExplainText;

    [SerializeField] private TMP_Text selectText;
    [SerializeField] private TMP_Text backText;
    [SerializeField] private RectTransform scrollView;
    [SerializeField] private RectTransform scrollContents;
    [SerializeField] private VerticalLayoutGroup layoutGroup;

    [SerializeField] private TextUiObject[] statObjects;
    [SerializeField] private TMP_Text itemCostText;
    [SerializeField] private StoreItemFrame[] storeItemFrames;

    private GameTables tables;
    private RelicCatalog relicCatalog;
    private IRelicInventory relics;
    private IWallet wallet;
    private ILocalization localization;
    private IKeyBindingService keyBindings;

    private readonly List<StoreItemData> items = new List<StoreItemData>();
    private UISpriteSource sprites;
    private string storeId;
    private int cursor;

    public StoreItemData Current => cursor < items.Count ? items[cursor] : null;
    public int Count => items.Count;

    private void Awake()
    {
        tables = Services.Get<GameTables>();
        relicCatalog = Services.Get<RelicCatalog>();
        relics = Services.Get<IRelicInventory>();
        wallet = Services.Get<IWallet>();
        localization = Services.Get<ILocalization>();
        keyBindings = Services.Get<IKeyBindingService>();
    }

    public void Open(string id, UISpriteSource spriteSource)
    {
        storeId = id;
        sprites = spriteSource;
        cursor = 0;
        Refresh();
    }

    // 구매 기록은 따로 두지 않는다: 이미 가진 유물이면 품절 (원본과 같다)
    public bool IsSoldOut(StoreItemData item)
    {
        if (item == null)
            return false;

        foreach (string owned in relics.Owned)
        {
            if (owned == item.id)
                return true;
        }
        return false;
    }

    // 끝에서 반대쪽 끝으로
    public void Move(int dir)
    {
        if (items.Count == 0)
            return;

        cursor = (cursor + dir + items.Count) % items.Count;
        RefreshCursor();
        ShowDetail();
    }

    // 구매 · 골드 변화 · 언어 변경 뒤 다시 그린다 (품절이 뒤로 가므로 고른 상품을 따라간다)
    public void Refresh()
    {
        string selectedId = Current?.id;
        BuildList();
        int index = selectedId != null ? items.FindIndex(x => x.id == selectedId) : -1;
        cursor = index >= 0 ? index : 0;

        popupText.text = localization.GetTalk(TalkTitle);
        selectText.text = string.Format(localization.GetTalk(TalkMove), KeyNames.Keyboard(keyBindings, InputNames.MoveUp), KeyNames.Keyboard(keyBindings, InputNames.MoveDown));
        backText.text = string.Format(localization.GetTalk(TalkBack), KeyNames.Keyboard(keyBindings, InputNames.Cancel));
        goldText.text = wallet.Gold.ToString("#,0");

        RefreshCursor();
        ShowDetail();
    }

    // 안 산 것 먼저, 품절은 뒤로 (표 순서 유지)
    private void BuildList()
    {
        items.Clear();
        var all = tables.GetStoreItems(storeId);
        foreach (var item in all)
        {
            if (!IsSoldOut(item))
                items.Add(item);
        }
        foreach (var item in all)
        {
            if (IsSoldOut(item))
                items.Add(item);
        }

        for (int i = 0; i < storeItemFrames.Length; i++)
        {
            bool shown = i < items.Count;
            storeItemFrames[i].gameObject.SetActive(shown);
            if (!shown)
                continue;

            var item = items[i];
            storeItemFrames[i].SetData(ItemName(item.id), sprites.Get(item.id), item.cost, IsSoldOut(item), wallet.Gold >= item.cost);
        }
    }

    private void RefreshCursor()
    {
        for (int i = 0; i < items.Count && i < storeItemFrames.Length; i++)
        {
            bool selected = i == cursor;
            storeItemFrames[i].SelectObjectActive(selected);
            if (selected)
                storeItemFrames[i].Expansion(SelectedScale);
            else
                storeItemFrames[i].Reduction();
        }
        ScrollToCursor();
    }

    // 한 화면에 들어가는 칸 수만큼씩 넘긴다
    private void ScrollToCursor()
    {
        if (storeItemFrames.Length == 0)
            return;

        float unit = storeItemFrames[0].Height + layoutGroup.spacing;
        int perPage = Mathf.Max(1, Mathf.FloorToInt((scrollView.rect.height + layoutGroup.spacing) / unit));
        int page = cursor / perPage;
        scrollContents.anchoredPosition = new Vector2(scrollContents.anchoredPosition.x, page * perPage * unit);
    }

    private void ShowDetail()
    {
        foreach (var statObject in statObjects)
            statObject.gameObject.SetActive(false);

        var item = Current;
        if (item == null)
        {
            itemTypeText.text = itemNameText.text = itemExplainText.text = itemCostText.text = string.Empty;
            return;
        }

        var data = tables.GetItem(item.id);
        itemTypeText.text = data != null && data.type == RelicType ? localization.GetTalk(TalkRelic) : data?.type;
        itemNameText.text = ItemName(item.id);
        itemExplainText.text = data != null ? localization.GetTalk(data.explain) : string.Empty;
        itemCostText.text = item.cost.ToString("#,0");

        var relic = relicCatalog.Get(item.id);
        if (relic == null)
            return;

        for (int i = 0; i < relic.Stats.Count && i < statObjects.Length; i++)
        {
            statObjects[i].gameObject.SetActive(true);
            statObjects[i].SetText(RelicCatalog.StatText(relic.Stats[i], localization));
        }
    }

    private string ItemName(string itemId)
    {
        var data = tables.GetItem(itemId);
        return data != null ? localization.GetTalk(data.name) : itemId;
    }
}
