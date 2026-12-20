// 무기 한 자루
// 지금은 Id 만 가진다. Id 는 무기 스킨 이름과 같다 (예: Berserker_Weapon_Red).
// 공격력 등 능력치는 이후에 추가한다.

public class Weapon
{
    public string Id { get; }

    public Weapon(string id)
    {
        Id = id;
    }
}
