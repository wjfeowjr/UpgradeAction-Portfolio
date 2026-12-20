// 파티 조회 창구 (카메라 · UI 등 바깥에서 쓰는 쪽)
// 교체는 플레이어 입력으로만 일어난다. 바깥에서는 현재 캐릭터와 변경 알림만 본다.

using System;
using System.Collections.Generic;

public interface IPlayerParty
{
    // 지금 조작 중인 캐릭터. 파티가 꾸려지기 전에는 null
    Player Current { get; }

    // 교체 순서대로 (0 번이 현재 캐릭터)
    IReadOnlyList<Player> Order { get; }

    // 현재 캐릭터가 바뀌었을 때 (이전, 현재). 파티가 처음 꾸려질 때는 이전이 null.
    event Action<Player, Player> CurrentChanged;

    // 도중에 동료가 합류했을 때 (교체 순서 맨 뒤에 들어온다)
    event Action<Player> MemberAdded;
}
