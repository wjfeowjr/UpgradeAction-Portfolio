// 캐릭터 창 [아이템] 페이지. 가진 아이템 목록(5열 격자)과 고른 아이템의 이름 · 설명.
// 열람만 한다 (원본도 결정 키 동작이 없다). 아이템이 없으면 빈 칸 하나와 안내문을 보여 준다.
// 아이템은 파티가 함께 가지므로 Q / E 로 캐릭터를 바꾸지 않는다.

using TMPro;
using UnityEngine;

public class ItemView : CharacterPageView
{
    private const int Cols = 5;
    private const float SelectedScale = 1.05f;
    private const int TalkEmptyName = 100000;
    private const int TalkEmptyExplain = 101000;

    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text itemExplainText;
    [SerializeField] private ItemFrame selectedItem;   // 고른 아이템 크게 보기
    [SerializeField] private ItemFrame[] itemFrames;   // 5 x 5

    private GameTables tables;
    private IItemInventory inventory;
    private int cursor;

    private int ItemCount => Mathf.Min(inventory.Items.Count, itemFrames.Length);
    private int Rows => Mathf.CeilToInt((float)ItemCount / Cols);

    protected override void Awake()
    {
        base.Awake();
        tables = Services.Get<GameTables>();
        inventory = Services.Get<IItemInventory>();
    }

    protected override void OnEnable()
    {
        cursor = 0;
        base.OnEnable();
    }

    protected override void HandleInput()
    {
        if (input.Cancel)
        {
            Back();
            return;
        }

        if (ItemCount == 0)
            return;

        int previous = cursor;
        if (input.Right)
            MoveRight();
        else if (input.Left)
            MoveLeft();
        else if (input.Down)
            MoveVertical(1);
        else if (input.Up)
            MoveVertical(-1);

        if (cursor != previous)
        {
            PlayMove();
            Refresh();
        }
    }

    // 줄 끝에서 다음 줄 처음으로, 마지막 칸에서 처음으로
    private void MoveRight()
    {
        int last = ItemCount - 1;
        cursor = cursor >= last ? 0 : cursor + 1;
    }

    // 줄 처음에서 이전 줄 끝으로, 첫 칸에서 마지막으로
    private void MoveLeft()
    {
        cursor = cursor == 0 ? ItemCount - 1 : cursor - 1;
    }

    private void MoveVertical(int dir)
    {
        int row = (cursor / Cols + dir + Rows) % Rows;
        cursor = Mathf.Min(row * Cols + cursor % Cols, ItemCount - 1);
    }

    protected override void RefreshTexts()
    {
        if (cursor >= ItemCount)
            cursor = 0;
        Refresh();
    }

    private void Refresh()
    {
        var items = inventory.Items;
        for (int i = 0; i < itemFrames.Length; i++)
        {
            // 아이템이 없으면 빈 칸 하나만
            bool shown = i < ItemCount || (ItemCount == 0 && i == 0);
            itemFrames[i].gameObject.SetActive(shown);
            if (!shown)
                continue;

            bool hasItem = i < ItemCount;
            itemFrames[i].SetData(hasItem ? sprites.Get(items[i].id) : null, hasItem ? items[i].count : 0);

            bool selected = hasItem && i == cursor;
            itemFrames[i].SelectObjectActive(selected);
            if (selected)
                itemFrames[i].Expansion(SelectedScale);
            else
                itemFrames[i].Reduction();
        }

        RefreshDetail(ItemCount > 0 ? items[cursor] : null);
    }

    private void RefreshDetail(OwnedItem item)
    {
        var data = item != null ? tables.GetItem(item.id) : null;
        selectedItem.gameObject.SetActive(data != null);
        if (data == null)
        {
            itemNameText.text = Talk(TalkEmptyName);
            itemExplainText.text = Talk(TalkEmptyExplain);
            return;
        }

        selectedItem.SetData(sprites.Get(item.id), item.count);
        itemNameText.text = Talk(data.name);
        itemExplainText.text = Talk(data.explain);
    }
}
