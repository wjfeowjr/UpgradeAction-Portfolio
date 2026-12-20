// 캐릭터 한 명의 장비
// 지금은 무기 한 칸만 있다. 장비가 바뀌면 Changed 가 발생한다 (무기 스킨 등이 받아서 갱신).
// 캐릭터별 인스턴스는 EquipmentInventory 가 만들고 세이브한다.

using System;

public class Equipment
{
    // 장착한 무기. 없으면 null.
    public Weapon Weapon { get; private set; }

    public bool HasWeapon => Weapon != null;

    public event Action Changed;

    public void EquipWeapon(Weapon weapon)
    {
        if (weapon == null)
        {
            UnequipWeapon();
            return;
        }

        Weapon = weapon;
        Changed?.Invoke();
    }

    public void UnequipWeapon()
    {
        if (Weapon == null)
            return;

        Weapon = null;
        Changed?.Invoke();
    }
}
