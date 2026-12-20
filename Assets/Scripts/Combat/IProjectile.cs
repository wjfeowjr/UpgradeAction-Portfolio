// 공격으로 파괴할 수 있는 투사체 (Missile, 이후 Grenade)

public interface IProjectile
{
    Faction OwnerFaction { get; }
    bool IsBoss { get; }
    void Delete();
}
