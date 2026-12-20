// 강철인간 (파이터) - 항상 슈퍼아머. 자원이 가득 찬 상태에서 맞으면 실드를 얻고 자원을 소모한다.

public class IronManPassive : PlayerPassiveBase
{
    public const string PassiveId = "IronMan";

    public override string Id => PassiveId;

    public override void OnEquip(IPassiveHost host)
    {
        host.SetBodyType(EBodyType.SuperArmor);
    }

    // 피해 적용 전에 걸어야 이번 피격부터 막는다
    public override void OnBeforeTakeDamage(IPassiveHost host)
    {
        if (host.Resource < host.MaxResource)
            return;

        var data = host.GetPassiveData(Id);
        host.AddShield(data.buffId, data.buffValue, data.buffTime);
        host.Resource = 0;
    }
}
