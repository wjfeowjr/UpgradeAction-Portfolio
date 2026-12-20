// 세이브 슬롯 관리
// 저장 매체(ISaveStorage), 이름 규칙(SaveSlotNaming), 버전 변환(SaveMigrator)은 주입받는다.
// 세이브 내용은 알지 못한다. 내용은 등록된 ISaveParticipant 가 채운다.

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class SaveService : ISaveService
{
    private readonly ISaveStorage storage;
    private readonly SaveSlotNaming naming;
    private readonly SaveMigrator migrator;
    private readonly List<ISaveParticipant> participants = new List<ISaveParticipant>();

    public SaveData Current { get; private set; }
    public int CurrentSlot { get; private set; }

    public SaveService(ISaveStorage storage, SaveSlotNaming naming, SaveMigrator migrator)
    {
        this.storage = storage;
        this.naming = naming;
        this.migrator = migrator;
    }

    public void Register(ISaveParticipant participant)
    {
        if (!participants.Contains(participant))
            participants.Add(participant);
    }

    public void Unregister(ISaveParticipant participant)
    {
        participants.Remove(participant);
    }

    public bool HasSave(int slot)
    {
        return SaveSlotNaming.IsValidSlot(slot) && storage.Exists(naming.GetName(slot));
    }

    public bool TryPeek(int slot, out SaveData data)
    {
        data = null;
        if (!SaveSlotNaming.IsValidSlot(slot))
            return false;

        if (!storage.TryRead(naming.GetName(slot), out data))
            return false;

        migrator.Migrate(data);
        return true;
    }

    public void NewGame(int slot)
    {
        ThrowIfInvalid(slot);

        // 이전 슬롯의 데이터가 새 슬롯으로 새어 들어가지 않도록 통째로 새로 만든다
        Current = new SaveData { version = SaveConst.CurrentVersion };
        CurrentSlot = slot;

        foreach (var participant in participants)
            participant.OnNewGame(Current);

        Save();
    }

    public bool Load(int slot)
    {
        ThrowIfInvalid(slot);

        if (!TryPeek(slot, out SaveData data))
            return false;

        Current = data;
        CurrentSlot = slot;

        foreach (var participant in participants)
            participant.OnLoaded(Current);

        return true;
    }

    public void Save()
    {
        if (Current == null)
        {
            Debug.LogWarning("[SaveService] 선택된 슬롯이 없어 저장하지 않습니다.");
            return;
        }

        foreach (var participant in participants)
            participant.OnSaving(Current);

        Current.lastSavedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        storage.Write(naming.GetName(CurrentSlot), Current);
    }

    public void Delete(int slot)
    {
        ThrowIfInvalid(slot);
        storage.Delete(naming.GetName(slot));

        // 플레이 중인 슬롯을 지웠으면 메모리의 세이브도 버린다 (다음 Save 로 되살아나지 않게)
        if (slot == CurrentSlot)
        {
            Current = null;
            CurrentSlot = 0;
        }
    }

    public void Copy(int srcSlot, int dstSlot)
    {
        ThrowIfInvalid(srcSlot);
        ThrowIfInvalid(dstSlot);

        if (srcSlot == dstSlot || !HasSave(srcSlot))
            return;

        storage.Copy(naming.GetName(srcSlot), naming.GetName(dstSlot));
    }

    private static void ThrowIfInvalid(int slot)
    {
        if (!SaveSlotNaming.IsValidSlot(slot))
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "잘못된 세이브 슬롯 번호입니다.");
    }
}
