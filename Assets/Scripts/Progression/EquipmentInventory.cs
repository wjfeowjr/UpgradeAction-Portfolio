// 플레이어 캐릭터별 장비
// - 캐릭터마다 Equipment 하나를 가지며, 씬이 바뀌어도 같은 인스턴스를 쓴다 (플레이어는 Awake 에서 받아 간다).
// - 세이브의 equipment 섹션을 읽고 쓴다 (ISaveParticipant). 로드하면 기존 인스턴스의 장비를 바꾼다.

using System;
using System.Collections.Generic;

[Serializable]
public class EquipmentSlots
{
    public string playerId;
    public string weaponId; // 비어 있으면 무기 없음
}

[Serializable]
public class EquipmentSaveData
{
    public List<EquipmentSlots> players = new List<EquipmentSlots>();
}

public interface IEquipmentInventory
{
    // 캐릭터의 장비 (없으면 빈 장비를 만든다)
    Equipment Get(string playerId);
}

public class EquipmentInventory : IEquipmentInventory, ISaveParticipant
{
    private readonly Dictionary<string, Equipment> equipmentByPlayer = new Dictionary<string, Equipment>();

    public Equipment Get(string playerId)
    {
        if (!equipmentByPlayer.TryGetValue(playerId, out var equipment))
        {
            equipment = new Equipment();
            equipmentByPlayer.Add(playerId, equipment);
        }
        return equipment;
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        UnequipAll();
        save.equipment = new EquipmentSaveData();
    }

    public void OnLoaded(SaveData save)
    {
        UnequipAll();

        var data = save.equipment ?? new EquipmentSaveData();
        foreach (var slots in data.players)
        {
            if (string.IsNullOrEmpty(slots.playerId) || string.IsNullOrEmpty(slots.weaponId))
                continue;
            Get(slots.playerId).EquipWeapon(new Weapon(slots.weaponId));
        }
    }

    public void OnSaving(SaveData save)
    {
        var data = new EquipmentSaveData();
        foreach (var pair in equipmentByPlayer)
        {
            if (!pair.Value.HasWeapon)
                continue;
            data.players.Add(new EquipmentSlots { playerId = pair.Key, weaponId = pair.Value.Weapon.Id });
        }
        save.equipment = data;
    }

    #endregion

    private void UnequipAll()
    {
        foreach (var equipment in equipmentByPlayer.Values)
            equipment.UnequipWeapon();
    }
}
