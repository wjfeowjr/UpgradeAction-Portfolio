// 캐릭터 창 [유물] 페이지. 가진 유물(왼쪽 4열 격자)을 캐릭터의 장착 슬롯(오른쪽)에 끼우고 뺀다.
// - 격자에서 결정: 내 유물이면 해제, 아니면 빈 칸에 장착. 빈 칸이 없으면 바꿔 낄 슬롯을 고른다.
// - 다른 캐릭터가 낀 유물이면 가져올지 묻는다.
// - 슬롯에서 결정: 유물이 있으면 해제, 빈 칸이면 그 칸에 낄 유물을 격자에서 고른다.
// - 격자 끝에서 좌우로 가면 슬롯으로 넘어간다. Q / E 로 캐릭터를 바꾼다 (슬롯을 고르는 중에는 막는다).
// 바꾼 것이 있으면 페이지를 나갈 때 저장한다.

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RelicView : CharacterPageView
{
    private const int Cols = 4;
    private const float SelectedScale = 1.05f;

    private const int TalkEmptyName = 102000;
    private const int TalkEmptyExplain = 103000;
    private const int TalkLockedName = 102001;
    private const int TalkLockedExplain = 103001;
    private const int TalkStealConfirm = 41000;

    private enum EZone
    {
        Grid,
        Slot,
    }

    [SerializeField] private TMP_Text relicNameText;
    [SerializeField] private TMP_Text relicExplainText;
    [SerializeField] private TextUiObject[] relicValueFrames;
    [SerializeField] private RelicFrame[] relicFrames;          // 유물 목록 격자
    [SerializeField] private RelicFrame[] equippedRelicFrames;  // 장착 슬롯

    private GameTables tables;
    private RelicCatalog catalog;
    private IRelicInventory inventory;
    private IPopupService popups;
    private ISaveService saves;

    private readonly List<string> owned = new List<string>();
    private EZone zone;
    private int gridCursor;
    private int slotCursor;
    private int selectedRelic = -1;  // 슬롯이 꽉 차서 바꿔 끼울 유물 (격자 칸)
    private int pendingSlot = -1;    // 빈 슬롯을 고른 뒤 낄 유물을 찾는 중 (슬롯 칸)
    private string stolenFrom;       // 다른 캐릭터에게서 가져오는 중이면 그 캐릭터
    private bool confirmActive;
    private int confirmEndFrame = -1; // 확인창을 닫은 그 결정 키가 여기서 또 처리되지 않게
    private bool changed;
    private Action<int> changeCharacter;

    private int RelicCount => Mathf.Min(owned.Count, relicFrames.Length);
    private int GridRows => Mathf.Max(1, Mathf.CeilToInt((float)RelicCount / Cols));
    private int SlotCount => equippedRelicFrames.Length;
    private bool InGrid => zone == EZone.Grid || pendingSlot >= 0;

    // 이 페이지는 Q / E 를 직접 처리한다
    public void BindCharacterChange(Action<int> onChange)
    {
        changeCharacter = onChange;
    }

    protected override void Awake()
    {
        base.Awake();
        tables = Services.Get<GameTables>();
        catalog = Services.Get<RelicCatalog>();
        inventory = Services.Get<IRelicInventory>();
        popups = Services.Get<IPopupService>();
        saves = Services.Get<ISaveService>();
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
        if (confirmActive || Time.frameCount == confirmEndFrame)
            return;

        if (pendingSlot < 0 && input.PrevCharacter)
            changeCharacter?.Invoke(-1);
        else if (pendingSlot < 0 && input.NextCharacter)
            changeCharacter?.Invoke(1);
        else if (input.Cancel)
            HandleCancel();
        else if (input.Submit)
            HandleSubmit();
        else
            HandleArrows();
    }

    #region 입력

    private void HandleCancel()
    {
        if (pendingSlot >= 0)
        {
            // 빈 슬롯 고르기를 취소하고 그 슬롯으로 돌아간다
            slotCursor = pendingSlot;
            pendingSlot = -1;
            zone = EZone.Slot;
            sound.Play(UISounds.Cancel);
            Refresh();
        }
        else if (zone == EZone.Slot && selectedRelic >= 0)
        {
            ResetToGrid();
            sound.Play(UISounds.Cancel);
            Refresh();
        }
        else
        {
            Back();
        }
    }

    private void HandleSubmit()
    {
        if (pendingSlot >= 0)
            SubmitForPendingSlot();
        else if (zone == EZone.Grid)
            SubmitGrid();
        else
            SubmitSlot();

        Refresh();
    }

    // 빈 슬롯을 고른 뒤 격자에서 유물을 골랐다
    private void SubmitForPendingSlot()
    {
        string relicId = RelicAt(gridCursor);
        if (relicId == null)
            return;

        string owner = inventory.OwnerOf(relicId);
        if (owner != null && owner != player.PlayerId)
        {
            ConfirmSteal(gridCursor, owner);
            return;
        }

        Equip(relicId);
        sound.Play(UISounds.Select);
        ResetToGrid();
    }

    private void SubmitGrid()
    {
        string relicId = RelicAt(gridCursor);
        if (relicId == null)
            return;

        string owner = inventory.OwnerOf(relicId);
        if (owner == player.PlayerId)
        {
            Unequip(player.PlayerId, relicId);
            sound.Play(UISounds.Select);
            ResetToGrid();
        }
        else if (owner != null)
        {
            ConfirmSteal(gridCursor, owner);
        }
        else
        {
            EquipOrChooseSlot(gridCursor, relicId);
        }
    }

    private void SubmitSlot()
    {
        // 슬롯이 꽉 차서 바꿔 끼울 칸을 고른 경우
        if (selectedRelic >= 0)
        {
            string relicId = RelicAt(selectedRelic);
            if (stolenFrom != null)
                Unequip(stolenFrom, relicId);
            inventory.EquipAt(player.PlayerId, relicId, slotCursor);
            changed = true;
            sound.Play(UISounds.Select);
            ResetToGrid();
            return;
        }

        var slots = inventory.SlotsOf(player.PlayerId);
        if (slotCursor >= slots.Count)
            return; // 잠긴 칸

        string slotRelic = slots[slotCursor];
        if (!string.IsNullOrEmpty(slotRelic))
        {
            Unequip(player.PlayerId, slotRelic);
            sound.Play(UISounds.Select);
            // 남은 유물이 있으면 격자로 돌아간다 (원본과 같다)
            if (!IsAllEmpty())
                ResetToGrid();
        }
        else if (RelicCount > 0)
        {
            // 빈 칸 → 낄 유물을 격자에서 고른다
            pendingSlot = slotCursor;
            zone = EZone.Grid;
            sound.Play(UISounds.Move);
        }
    }

    private void HandleArrows()
    {
        var before = (zone, gridCursor, slotCursor);

        if (InGrid)
            MoveInGrid();
        else
            MoveInSlots();

        if ((zone, gridCursor, slotCursor) != before)
        {
            sound.Play(UISounds.Move);
            Refresh();
        }
    }

    private void MoveInGrid()
    {
        int last = RelicCount - 1;
        int row = gridCursor / Cols;
        int col = gridCursor % Cols;

        if (input.Right)
        {
            int rowLastCol = Mathf.Min(row * Cols + Cols - 1, last) % Cols;
            if ((last < 0 || col == rowLastCol) && pendingSlot < 0)
            {
                zone = EZone.Slot; // 줄 끝 → 첫 슬롯
                slotCursor = 0;
            }
            else
            {
                gridCursor = Mathf.Min(gridCursor + 1, last);
            }
        }
        else if (input.Left)
        {
            if ((last < 0 || col == 0) && pendingSlot < 0)
            {
                zone = EZone.Slot; // 줄 처음 → 마지막 슬롯
                slotCursor = SlotCount - 1;
            }
            else
            {
                gridCursor = Mathf.Max(gridCursor - 1, row * Cols);
            }
        }
        else if (input.Down && last >= 0)
        {
            gridCursor = Mathf.Min((row + 1) % GridRows * Cols + col, last);
        }
        else if (input.Up && last >= 0)
        {
            gridCursor = Mathf.Min((row - 1 + GridRows) % GridRows * Cols + col, last);
        }
    }

    private void MoveInSlots()
    {
        if (input.Right)
        {
            if (slotCursor == SlotCount - 1)
            {
                zone = EZone.Grid; // 마지막 슬롯 → 격자 첫 칸
                gridCursor = 0;
            }
            else
            {
                slotCursor++;
            }
        }
        else if (input.Left)
        {
            if (slotCursor == 0)
            {
                zone = EZone.Grid; // 첫 슬롯 → 격자 마지막 줄 끝
                gridCursor = Mathf.Max(0, Mathf.Min(GridRows * Cols - 1, RelicCount - 1));
            }
            else
            {
                slotCursor--;
            }
        }
    }

    #endregion

    #region 장착

    // 빈 칸이 있으면 바로 장착, 없으면 바꿔 낄 슬롯을 고른다
    private void EquipOrChooseSlot(int relicIndex, string relicId)
    {
        if (inventory.HasEmptySlot(player.PlayerId))
        {
            Equip(relicId);
            sound.Play(UISounds.Select);
            ResetToGrid();
        }
        else
        {
            selectedRelic = relicIndex;
            zone = EZone.Slot;
            slotCursor = 0;
            sound.Play(UISounds.Move);
        }
    }

    private void ConfirmSteal(int relicIndex, string owner)
    {
        confirmActive = true;
        string ownerName = Talk(tables.GetPlayer(owner)?.talk ?? 0);
        popups.Select(string.Format(Talk(TalkStealConfirm), ownerName),
            onYes: () => StealConfirmed(relicIndex, owner),
            onNo: StealCanceled);
    }

    private void StealConfirmed(int relicIndex, string owner)
    {
        confirmActive = false;
        confirmEndFrame = Time.frameCount;
        string relicId = RelicAt(relicIndex);

        if (inventory.HasEmptySlot(player.PlayerId))
        {
            Unequip(owner, relicId);
            Equip(relicId);
            sound.Play(UISounds.Select);
            ResetToGrid();
        }
        else
        {
            // 슬롯이 꽉 참 → 바꿔 낄 칸을 고른 뒤 가져온다
            stolenFrom = owner;
            selectedRelic = relicIndex;
            zone = EZone.Slot;
            slotCursor = 0;
            sound.Play(UISounds.Move);
        }
        Refresh();
    }

    private void StealCanceled()
    {
        confirmActive = false;
        confirmEndFrame = Time.frameCount;
        stolenFrom = null;
        sound.Play(UISounds.Cancel);
        Refresh();
    }

    private void Equip(string relicId)
    {
        inventory.Equip(player.PlayerId, relicId);
        changed = true;
    }

    private void Unequip(string playerId, string relicId)
    {
        inventory.Unequip(playerId, relicId);
        changed = true;
    }

    private void ResetToGrid()
    {
        selectedRelic = -1;
        pendingSlot = -1;
        stolenFrom = null;
        zone = EZone.Grid;
    }

    #endregion

    #region 표시

    protected override void RefreshTexts()
    {
        if (!player)
            return;

        // 캐릭터가 바뀌면 격자 첫 칸부터
        owned.Clear();
        owned.AddRange(inventory.Owned);
        gridCursor = 0;
        slotCursor = 0;
        confirmActive = false;
        ResetToGrid();
        Refresh();
    }

    private void Refresh()
    {
        RefreshFrames();
        RefreshCursors();
        RefreshDetail();
    }

    private void RefreshFrames()
    {
        for (int i = 0; i < relicFrames.Length; i++)
        {
            bool shown = i < RelicCount;
            relicFrames[i].gameObject.SetActive(shown);
            if (!shown)
                continue;

            string owner = inventory.OwnerOf(owned[i]);
            relicFrames[i].ViewSlot();
            relicFrames[i].SetData(sprites.Get(owned[i]), owner != null ? sprites.Face(owner) : null);
        }

        var slots = inventory.SlotsOf(player.PlayerId);
        for (int i = 0; i < SlotCount; i++)
        {
            if (i < slots.Count)
            {
                equippedRelicFrames[i].ViewSlot();
                equippedRelicFrames[i].SetData(string.IsNullOrEmpty(slots[i]) ? null : sprites.Get(slots[i]), null);
            }
            else
            {
                equippedRelicFrames[i].LockSlot();
            }
        }
    }

    private void RefreshCursors()
    {
        for (int i = 0; i < RelicCount; i++)
            Highlight(relicFrames[i], (InGrid && i == gridCursor) || i == selectedRelic);

        for (int i = 0; i < SlotCount; i++)
            Highlight(equippedRelicFrames[i], (zone == EZone.Slot && pendingSlot < 0 && i == slotCursor) || i == pendingSlot);
    }

    private static void Highlight(RelicFrame frame, bool on)
    {
        frame.SelectObjectActive(on);
        if (on)
            frame.Expansion(SelectedScale);
        else
            frame.Reduction();
    }

    // 커서가 가리키는 유물의 이름 · 설명 · 능력치
    private void RefreshDetail()
    {
        foreach (var valueFrame in relicValueFrames)
            valueFrame.gameObject.SetActive(false);

        if (!InGrid)
        {
            var slots = inventory.SlotsOf(player.PlayerId);
            if (slotCursor >= slots.Count)
            {
                relicNameText.text = Talk(TalkLockedName);
                relicExplainText.text = Talk(TalkLockedExplain);
                return;
            }
        }

        var info = catalog.Get(InGrid ? RelicAt(gridCursor) : inventory.SlotsOf(player.PlayerId)[slotCursor]);
        if (info == null)
        {
            relicNameText.text = Talk(TalkEmptyName);
            relicExplainText.text = Talk(TalkEmptyExplain);
            return;
        }

        relicNameText.text = Talk(info.NameTalk);
        relicExplainText.text = Talk(info.ExplainTalk);
        for (int i = 0; i < info.Stats.Count && i < relicValueFrames.Length; i++)
        {
            relicValueFrames[i].gameObject.SetActive(true);
            relicValueFrames[i].SetText(StatText(info.Stats[i]));
        }
    }

    private string StatText(RelicStat stat) => RelicCatalog.StatText(stat, localization);

    private bool IsAllEmpty()
    {
        foreach (string slot in inventory.SlotsOf(player.PlayerId))
        {
            if (!string.IsNullOrEmpty(slot))
                return false;
        }
        return true;
    }

    private string RelicAt(int index) => index >= 0 && index < RelicCount ? owned[index] : null;

    #endregion
}
