// 파티: 캐릭터들을 들고 교체 순서대로 돌린다
// 한 번에 한 명만 활성화된다. 교체하면 맨 앞 캐릭터가 맨 뒤로 가고 다음 캐릭터가 나온다.
// HP 는 파티가 공유한다. 현재 캐릭터의 HP 가 바뀌면 나머지도 같은 값이 된다 (최대 HP 를 넘지 않게).
// 캐릭터 생성은 씬의 PlayerPartySpawner 가 하고, 여기에는 만들어진 캐릭터를 넘긴다. 도중에 합류한 동료는 AddMember 로 맨 뒤에 넣는다.

using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerParty : IPlayerParty
{
    private readonly List<Player> order = new List<Player>();
    private readonly Dictionary<Player, Action> healthHandlers = new Dictionary<Player, Action>();
    private readonly Dictionary<Player, Action> changeHandlers = new Dictionary<Player, Action>();

    public Player Current => order.Count > 0 ? order[0] : null;
    public IReadOnlyList<Player> Order => order;

    public event Action<Player, Player> CurrentChanged;
    public event Action<Player> MemberAdded;

    // 캐릭터들을 파티로 꾸린다. 첫 번째 캐릭터만 position 에 활성화한다.
    public void SetMembers(IReadOnlyList<Player> members, Vector3 position)
    {
        Clear();

        foreach (var member in members)
        {
            if (member)
                Join(member);
        }

        if (order.Count == 0)
            return;

        RefreshCanSwitch();

        var first = order[0];
        first.transform.position = position;
        first.Flip(1);
        first.gameObject.SetActive(true);
        ShareHealth(first);

        CurrentChanged?.Invoke(null, first);
    }

    // 현재 캐릭터를 다른 위치로 옮긴다 (방을 넘어갈 때). 하던 동작 · 속도 · 발판 통과 상태를 정리하고 오른쪽을 본다.
    public void MoveTo(Vector3 position)
    {
        var current = Current;
        if (!current)
            return;

        current.CancelMotion();
        current.ClearIgnorePlatform();
        current.ClearLastPlatform();
        current.transform.position = position;
        current.Flip(1);
        Physics2D.SyncTransforms();
    }

    // 도중에 합류한 동료. 꺼진 채로 교체 순서 맨 뒤에 들어오고, HP 는 현재 캐릭터에 맞춘다.
    // index 를 주면 그 자리에 넣는다 (0 은 현재 캐릭터 자리라 1 이상만).
    public void AddMember(Player member, int index = -1)
    {
        if (!member || order.Contains(member))
            return;

        Join(member);
        if (index >= 1 && index < order.Count - 1)
        {
            order.RemoveAt(order.Count - 1);
            order.Insert(index, member);
        }
        RefreshCanSwitch();
        if (Current)
            ShareHealth(Current);

        MemberAdded?.Invoke(member);
    }

    public void Clear()
    {
        foreach (var member in order)
        {
            if (!member)
                continue;

            member.HealthChanged -= healthHandlers[member];
            member.ChangeCharacterRequested -= changeHandlers[member];
        }

        order.Clear();
        healthHandlers.Clear();
        changeHandlers.Clear();
    }

    // 다음 캐릭터로 교체한다. requester 는 교체를 요청한 캐릭터 (현재 캐릭터가 아니면 무시).
    private void Change(Player requester)
    {
        if (order.Count < 2 || requester != Current)
            return;

        var previous = order[0];
        var next = order[1];

        previous.ClearAllBuffs();

        // 이전 캐릭터의 위치 · 방향 · 착지 상태를 이어받는다
        next.ReceiveChangeData(previous);
        previous.gameObject.SetActive(false);
        next.gameObject.SetActive(true);
        next.transform.position = previous.transform.position;
        next.transform.localScale = previous.transform.localScale;

        // 맨 앞을 맨 뒤로
        order.RemoveAt(0);
        order.Add(previous);

        next.ApplyPassiveOnChanged();
        next.ChangeAttack().Forget();

        CurrentChanged?.Invoke(previous, next);
    }

    private void Join(Player member)
    {
        order.Add(member);
        member.gameObject.SetActive(false);

        Action onHealth = () => ShareHealth(member);
        Action onChange = () => Change(member);
        healthHandlers[member] = onHealth;
        changeHandlers[member] = onChange;
        member.HealthChanged += onHealth;
        member.ChangeCharacterRequested += onChange;
    }

    private void RefreshCanSwitch()
    {
        bool canSwitch = order.Count > 1;
        foreach (var member in order)
            member.CanSwitchCharacter = canSwitch;
    }

    // 현재 캐릭터의 HP 를 나머지에게 맞춘다
    private void ShareHealth(Player source)
    {
        if (source != Current)
            return;

        int hp = source.Stats.Current.hp;
        foreach (var member in order)
        {
            if (member == source || !member)
                continue;

            member.Stats.Current.hp = Mathf.Min(hp, member.Stats.Current.maxHp);
        }
    }
}
