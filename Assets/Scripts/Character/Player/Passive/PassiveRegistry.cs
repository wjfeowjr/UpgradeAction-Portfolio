// 패시브 id → 구현
// 패시브를 추가할 때는 파일 하나와 여기 한 줄이면 된다.

using System.Collections.Generic;

public static class PassiveRegistry
{
    private static readonly Dictionary<string, PlayerPassiveBase> passiveById = new Dictionary<string, PlayerPassiveBase>();

    static PassiveRegistry()
    {
        Register(new FuryPassive());
        Register(new SmileShotPassive());
        Register(new IronManPassive());
    }

    private static void Register(PlayerPassiveBase passive)
    {
        passiveById[passive.Id] = passive;
    }

    // 등록되지 않은 id(빈 문자열 포함)는 null
    public static PlayerPassiveBase Get(string passiveId)
    {
        if (string.IsNullOrEmpty(passiveId))
            return null;

        return passiveById.TryGetValue(passiveId, out var passive) ? passive : null;
    }
}
