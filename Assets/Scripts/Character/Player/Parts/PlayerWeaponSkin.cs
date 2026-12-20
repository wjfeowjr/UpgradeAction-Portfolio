// 장비의 무기에 맞춰 무기 스킨을 입힌다
// 장착한 무기가 있으면 무기 Id 스킨, 없으면 {캐릭터}_Weapon_Basic 스킨.
// 무기 스킨이 없는 스킨 Id 면 경고하고 기본 스킨을 입힌다.

using System;
using UnityEngine;

public class PlayerWeaponSkin : IDisposable
{
    private readonly string playerId;
    private readonly Equipment equipment;
    private readonly WeaponSpriteSync sync;
    private readonly WeaponSkinCatalog catalog;

    public PlayerWeaponSkin(string playerId, Equipment equipment, WeaponSpriteSync sync, WeaponSkinCatalog catalog)
    {
        this.playerId = playerId;
        this.equipment = equipment;
        this.sync = sync;
        this.catalog = catalog;

        equipment.Changed += Apply;
        Apply();
    }

    public void Dispose()
    {
        equipment.Changed -= Apply;
    }

    private void Apply()
    {
        if (!sync || !catalog)
            return;

        string basicId = WeaponSkinCatalog.BasicSkinId(playerId);
        string skinId = equipment.HasWeapon ? equipment.Weapon.Id : basicId;

        var skin = catalog.Get(skinId);
        if (!skin && skinId != basicId)
        {
            Debug.LogWarning($"[PlayerWeaponSkin] {skinId} 스킨이 없어 {basicId} 를 입힙니다.");
            skin = catalog.Get(basicId);
        }
        if (!skin)
        {
            Debug.LogWarning($"[PlayerWeaponSkin] {basicId} 스킨이 없습니다. WeaponSkinCatalog 를 확인하세요.");
            return;
        }

        sync.SetSkin(skin);
    }
}
