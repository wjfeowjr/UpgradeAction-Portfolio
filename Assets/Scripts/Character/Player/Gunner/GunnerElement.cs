// 거너 속성 주입 상태 (얼음 · 번개 · 불)
// 속성 버프가 걸려 있으면 공격 · 투사체 id 뒤에 _Ice / _Lightning / _Fire 가 붙는다.
// 스킬은 쓸 때마다 버프 횟수를 하나씩 쓰고, 다 쓰면 버프가 남아 있어도 속성이 붙지 않는다.
// 평타는 횟수를 쓰지 않는다.

public static class GunnerElement
{
    public const string Ice = "Ice";
    public const string Lightning = "Lightning";
    public const string Fire = "Fire";

    // 지금 붙는 속성. 없으면 null. consume 이 true 면 버프 횟수를 하나 쓴다.
    public static string Current(IPlayerSkillHost host, bool consume)
    {
        if (TryUse(host.FindBuff(EBuffType.ElementalIce), consume, out bool iceOk))
            return iceOk ? Ice : null;
        if (TryUse(host.FindBuff(EBuffType.ElementalLightning), consume, out bool lightningOk))
            return lightningOk ? Lightning : null;
        if (TryUse(host.FindBuff(EBuffType.ElementalFire), consume, out bool fireOk))
            return fireOk ? Fire : null;
        return null;
    }

    // 버프가 있으면 true. ok 는 속성을 붙일 수 있는지.
    private static bool TryUse(Buff buff, bool consume, out bool ok)
    {
        ok = false;
        if (buff == null)
            return false;

        if (!consume)
        {
            ok = true;
            return true;
        }

        if (buff.currentCount > 0)
        {
            buff.currentCount -= 1;
            ok = true;
        }
        return true;
    }

    // id 뒤에 속성을 붙인다
    public static string With(string id, string element)
    {
        return string.IsNullOrWhiteSpace(element) ? id : $"{id}_{element}";
    }

    public static string Flash(string element) => element switch
    {
        Fire => "FireFlash",
        Lightning => "LightningFlash",
        Ice => "IceFlash",
        _ => GunnerIds.Flash,
    };

    public static string ChargeEffect(string element) => element switch
    {
        Fire => "FireChargeEffect",
        Lightning => "LightningChargeEffect",
        Ice => "IceChargeEffect",
        _ => GunnerIds.ChargeEffect,
    };
}
