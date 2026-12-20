// 분노 (광전사) - 자원이 가득 차면 폭발을 일으키고 버프를 얻은 뒤 자원을 모두 소모한다

public class FuryPassive : PlayerPassiveBase
{
    public const string PassiveId = "Fury";
    private const string ExplosionId = "Berserker_FuryExplosion";

    public override string Id => PassiveId;

    public override void OnGainResource(IPassiveHost host)
    {
        if (host.Resource < host.MaxResource)
            return;

        host.SpawnAttackAtCenter(ExplosionId);

        var data = host.GetPassiveData(Id);
        host.AddBuff(data.buffId, data.buffValue, data.buffTime, 0);

        host.Resource = 0;
    }
}
