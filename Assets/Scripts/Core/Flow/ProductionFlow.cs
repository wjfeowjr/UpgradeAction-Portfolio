// 연출(컷신) 상태.
// 조작 스위치 · 연출 중 고정 · 보스 메시지 · 방 이동 중 표시와 연출 대기의 취소 토큰, 대화할 때의 동료 대열을 맡는다.
//
// 취소: Restart 는 이전 토큰을 취소하지 않는다 (연출 도중 방 이동 · 함정 리스폰이 일어나도 연출은 이어진다).
// 모든 토큰은 씬 수명에 묶여 있어, 씬을 떠날 때(EndScene) 한꺼번에 취소된다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public interface IProductionFlow
{
    // 플레이어 조작 · 몬스터 깨우기 · 입구 · 상호작용의 공통 스위치.
    // false 로 바뀌면 현재 캐릭터의 이동을 멈춘다 (좌우 방 이동 중에는 멈칫하지 않도록 건너뛴다).
    bool ControlEnabled { get; set; }

    // 연출 중 모든 캐릭터를 서 있게 고정
    bool StandLock { get; set; }

    // 보스 등장 메시지가 떠 있다 (팝업 · 일시정지 입력을 막는다)
    bool BossMessageShowing { get; set; }

    // 좌우 방 이동 연출 중
    bool RoomMoving { get; set; }

    // 지금 연출의 취소 토큰. 씬을 떠날 때 취소된다
    CancellationToken Token { get; }

    // 새 연출을 시작할 때 새 토큰을 받는다
    CancellationToken Restart();

    // 조작을 끄고 현재 캐릭터를 무적으로
    void StopPlayer();

    // 조작을 켜고 현재 캐릭터의 무적을 푼다
    void ResumePlayer();

    // 대화할 때 합류한 동료를 꺼내 현재 캐릭터 옆에 gap 간격으로 줄 세운다 (광전사가 맨 앞)
    UniTask GatherParty(float gap);

    // 대화가 끝나면 현재 캐릭터가 아닌 동료를 다시 숨긴다
    void DismissParty();

    // 씬을 떠날 때 (ISceneLoader.Unloading): 진행 중인 연출을 모두 취소하고 표시를 거둔다
    void EndScene();
}

public class ProductionFlow : IProductionFlow
{
    private CancellationTokenSource scene = new CancellationTokenSource();
    private CancellationTokenSource current;
    private bool controlEnabled;

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;

    public bool StandLock { get; set; }
    public bool BossMessageShowing { get; set; }
    public bool RoomMoving { get; set; }

    public ProductionFlow()
    {
        current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
    }

    public bool ControlEnabled
    {
        get => controlEnabled;
        set
        {
            controlEnabled = value;
            // 연출 진입(false 전환) 시 누른 채였던 Move 상태 · 잔여 속도만 정리한다.
            // 입력 플래그는 유지 → 다시 true 가 되면 키를 다시 누르지 않아도 홀드 중인 방향으로 이어서 움직인다.
            if (!value && !RoomMoving && CurPlayer)
            {
                CurPlayer.Stop();
                CurPlayer.StopVelocity_X();
            }
        }
    }

    public CancellationToken Token => current.Token;

    public CancellationToken Restart()
    {
        // 이전 토큰은 그대로 둔다 (씬 토큰이 취소될 때 함께 취소된다)
        current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);
        return current.Token;
    }

    public void EndScene()
    {
        scene.Cancel();
        scene.Dispose();
        scene = new CancellationTokenSource();
        current = CancellationTokenSource.CreateLinkedTokenSource(scene.Token);

        // 취소된 연출이 거두지 못한 표시. 조작은 새 씬의 방이 다시 켠다
        StandLock = false;
        BossMessageShowing = false;
        RoomMoving = false;
    }

    public void StopPlayer()
    {
        ControlEnabled = false;
        if (CurPlayer)
            CurPlayer.Immortal = true;
    }

    public void ResumePlayer()
    {
        ControlEnabled = true;
        if (CurPlayer)
        {
            CurPlayer.Immortal = false;
            CurPlayer.Dodge = false;
        }
    }

    public async UniTask GatherParty(float gap)
    {
        var pool = Services.Get<IPlayerPool>();
        var roster = Services.Get<IPartyRoster>();
        var berserker = pool.Get(ConstValues.Berserker);
        var gunner = pool.Get(ConstValues.Gunner);
        var fighter = pool.Get(ConstValues.Fighter);

        var berserkerPos = CurPlayer.transform.position;
        var gunnerPos = new Vector2(berserkerPos.x + gap, berserkerPos.y);
        var fighterPos = new Vector2(gunnerPos.x + gap, berserkerPos.y);
        int side = gap >= 0 ? 1 : -1;

        if (roster.Has(ConstValues.Berserker))
        {
            berserker.gameObject.SetActive(true);
            berserker.transform.position = berserkerPos;
            berserker.Flip(CurPlayer.transform.localScale.x >= 0 ? 1 : -1);
        }

        if (roster.Has(ConstValues.Gunner))
        {
            gunner.gameObject.SetActive(true);
            gunner.transform.position = berserkerPos;
            gunner.Flip(side);
        }

        if (roster.Has(ConstValues.Fighter))
        {
            fighter.gameObject.SetActive(true);
            fighter.transform.position = berserkerPos;
            fighter.Flip(side);
        }

        if (gunner.gameObject.activeSelf)
        {
            if (await gunner.EpisodeMove(gunnerPos, gunner.Stats.Current.moveSpeed, side).SuppressCancellationThrow())
                return;
            gunner.Flip(-side);
        }

        if (fighter.gameObject.activeSelf)
        {
            if (await fighter.EpisodeMove(fighterPos, fighter.Stats.Current.moveSpeed, side).SuppressCancellationThrow())
                return;
            fighter.Flip(-side);
        }
    }

    public void DismissParty()
    {
        var pool = Services.Get<IPlayerPool>();
        foreach (string id in new[] { ConstValues.Berserker, ConstValues.Gunner, ConstValues.Fighter })
        {
            var member = pool.Get(id);
            if (member && member.gameObject.activeSelf && member != CurPlayer)
            {
                member.SpawnEffect(ConstValues.BangEffect, member.CenterPos.position);
                member.gameObject.SetActive(false);
            }
        }
    }
}
