// 캐릭터 셋을 타이틀에서 미리 만들어 풀(DontDestroyOnLoad)에 둔다.
// 연출이 합류 전 캐릭터도 꺼내 쓰므로 합류 여부와 상관없이 셋 다 만든다.
// 교체 순서 · HP 공유 · 교체 처리는 PlayerParty, 합류한 캐릭터와 저장 순서는 PartyRoster 가 맡는다.

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public interface IPlayerPool
{
    // 만들어 둔 캐릭터 전부 (합류하지 않은 캐릭터 포함)
    IReadOnlyList<Player> All { get; }

    // Player.json 의 id. 없으면 null
    Player Get(string playerId);

    // 타이틀에서 슬롯을 골랐을 때
    void Create();

    // 타이틀로 돌아갈 때 (오브젝트는 풀이 지운다)
    void Clear();

    // 저장된 교체 순서대로 파티를 꾸리고 첫 캐릭터를 꺼낸다
    void BuildParty();

    // 동료 합류. 교체 순서는 고정 로테이션을 따른다 (현재 캐릭터 기준 상대 위치)
    void Join(string playerId);

    // 방에 들어설 때 (새로 시작 · 이어하기 · 게임오버 후): 테이블 값으로 되돌리고 쿨타임을 채운다
    void ResetForRun();

    // 방의 회복 지점
    void RefillHp();

    void ClearIgnorePlatforms();

    // 포션을 최대치(기본 + 늘어난 수)로 채운다 (방에 들어설 때 · 세이브 지점 · 포션 획득)
    void RefillPotions();

    // 함정에 맞은 플레이어를 마지막 안전 지점으로 되돌린다
    void RespawnAtMarker(Player player);
}

public class PlayerPool : IPlayerPool
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    // 고정 로테이션: Berserker → Gunner → Fighter → Berserker → ...
    private static readonly string[] Rotation =
    {
        ConstValues.Berserker,
        ConstValues.Gunner,
        ConstValues.Fighter,
    };

    private readonly IObjectPool pool;
    private readonly PlayerParty party;
    private readonly IPartyRoster roster;
    private readonly IPotionUpgrade potions;
    private readonly List<Player> players = new List<Player>();

    public IReadOnlyList<Player> All => players;

    public PlayerPool(IObjectPool pool, PlayerParty party, IPartyRoster roster, IPotionUpgrade potions)
    {
        this.pool = pool;
        this.party = party;
        this.roster = roster;
        this.potions = potions;
        potions.Changed += RefillPotions;
        // 교체가 끝날 때마다 교체 순서를 저장한다
        party.CurrentChanged += (_, _) => roster.SetOrder(PartyOrderIds());
    }

    public void Create()
    {
        players.Clear();
        foreach (string id in Rotation)
        {
            var player = pool.Spawn(id, Vector3.zero).GetComponent<Player>();
            player.name = player.name.Split('(')[0];
            player.gameObject.SetActive(false);
            players.Add(player);
        }
    }

    public void Clear()
    {
        players.Clear();
    }

    public Player Get(string playerId)
    {
        foreach (var player in players)
        {
            if (player && player.name == playerId)
                return player;
        }
        return null;
    }

    public void BuildParty()
    {
        var members = new List<Player>();
        foreach (string id in roster.Members)
        {
            var player = Get(id);
            if (player)
                members.Add(player);
        }

        var first = members.Count > 0 ? members[0] : null;
        party.SetMembers(members, first ? first.transform.position : Vector3.zero);
    }

    // 예) [Gunner, Berserker]에 Fighter 추가 시 → [Gunner, Fighter, Berserker]
    public void Join(string playerId)
    {
        if (roster.Has(playerId))
            return;

        int index = RotationIndex(roster.Members, playerId);
        if (!roster.Add(playerId, index))
            return;

        var member = Get(playerId);
        if (member && party.Current)
        {
            party.AddMember(member, index);
            roster.SetOrder(PartyOrderIds());
        }
    }

    public void ResetForRun()
    {
        foreach (var player in players)
            player.ResetForRun();
    }

    public void RefillHp()
    {
        foreach (var player in players)
            player.RefillHp();
    }

    public void RefillPotions()
    {
        foreach (var player in players)
            player.SetPotionCount(potions.Bonus);
    }

    public void ClearIgnorePlatforms()
    {
        foreach (var player in players)
            player.ClearIgnorePlatform();
    }

    /// <summary>
    /// 대상 플레이어를 인자로 받아 끝까지 그 참조만 쓴다.
    /// 연출이 1초가량 이어지는 동안 캐릭터가 교체되면, 현재 캐릭터를 다시 읽을 경우
    /// TrapRespawning 을 켠 캐릭터와 끈 캐릭터가 어긋나 켜진 쪽이 영원히 무적이 된다.
    /// </summary>
    public void RespawnAtMarker(Player player)
    {
        if (player)
            RespawnAsync(player).Forget();
    }

    private static async UniTaskVoid RespawnAsync(Player player)
    {
        const float delay1 = 0.3f;
        const float delay2 = 0.1f;

        // 함정 피해를 입은 그 프레임에 즉시 완전 무적 — ignoreImmortal인 함정도 막아 2회 피격 방지
        player.TrapRespawning = true;
        player.Immortal = true;
        Production.ControlEnabled = false;

        Production.Restart();
        var ct = Production.Token;

        // 연출 도중 취소되더라도 TrapRespawning 은 반드시 거둔다
        try
        {
            if (!await Wait.Seconds(delay1, ct))
                return;

            player.SpawnEffect(ConstValues.BangEffect, player.CenterPos.position);
            player.gameObject.SetActive(false);
            if (!await Wait.Seconds(delay1, ct))
                return;

            player.transform.position = player.GetLastMarkerPosition();
            if (!await Wait.Seconds(delay1, ct))
                return;

            player.SpawnEffect(ConstValues.BangEffect, player.CenterPos.position);
            player.gameObject.SetActive(true);

            if (!await Wait.Seconds(delay2, ct))
                return;

            Production.ControlEnabled = true;
        }
        finally
        {
            player.Immortal = false;
            player.Dodge = false;
            player.TrapRespawning = false;
        }
    }

    // 넣을 자리: 첫 캐릭터를 기준으로 로테이션 상의 상대 위치가 맞는 곳
    private static int RotationIndex(IReadOnlyList<string> members, string playerId)
    {
        if (members.Count == 0)
            return 0;

        int cycleLen = Rotation.Length;
        int anchorIdx = Array.IndexOf(Rotation, members[0]);
        int Rank(string id) => (Array.IndexOf(Rotation, id) - anchorIdx + cycleLen) % cycleLen;

        int rank = Rank(playerId);
        for (int i = 1; i < members.Count; i++)
        {
            if (rank < Rank(members[i]))
                return i;
        }
        return members.Count;
    }

    private IEnumerable<string> PartyOrderIds()
    {
        foreach (var member in party.Order)
            yield return member.PlayerId;
    }
}
