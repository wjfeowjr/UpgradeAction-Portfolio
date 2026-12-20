// 방 이동
// - 현재 방을 들고, 방을 바꿀 때의 공통 순서(나간 방 끄기 → 들어갈 방 켜기 → 현재 방 지정)를 한곳에서 한다.
// - 입구 이동: 걸어 나가기 → 페이드 아웃 → 배치 → 페이드 인 → 걸어 들어오기
// - 순간 이동(세이브 포인트 패스트 트래블 · 포탈): 사라지는 이펙트 → 페이드 → 도착 지점 → 나타나는 이펙트
// 방 안의 구성(몬스터 · 트랩 · 세이브 포인트 …)은 Room.Enter 가 맡는다.
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum ETravelArrival
{
    SavePoint,  // 세이브 포인트 패스트 트래블. 도착하면 그 방이 세이브 포인트가 된다.
    Portal,     // 포탈. 배경음은 끊지 않는다.
}

public interface IRoomNavigator
{
    Room Current { get; }

    // 시작할 때처럼 이동 연출 없이 현재 방만 정한다
    void SetCurrent(Room room);

    // 나간 방을 끄고 들어갈 방을 켠다 (연출 없이). 연출 코드가 자기 페이드 사이에 부른다.
    void SwitchTo(Room target);

    // 입구를 지나 옆 방으로
    UniTask EnterThroughAsync(Room target, int entranceIdx, EntranceDir dir);

    // 세이브 포인트 · 포탈로 순간 이동
    UniTask TravelAsync(string roomId, ETravelArrival arrival);

    // 현재 방의 지역 이름을 알린다 (NoticePresenter 가 그린다)
    void AnnouncePlace();
}

public class RoomNavigator : IRoomNavigator
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private const float EntranceFadeTime = 0.1f;
    private const float TravelFadeTime = 0.25f;
    private const float TravelStepDelay = 0.5f;

    private readonly IScreenFader fader;
    private readonly IRoomProgress progress;
    private readonly System.Func<string, Room> findRoom;

    public Room Current { get; private set; }

    public RoomNavigator(IScreenFader fader, IRoomProgress progress, System.Func<string, Room> findRoom)
    {
        this.fader = fader;
        this.progress = progress;
        this.findRoom = findRoom;
    }

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;
    private static CancellationToken ProductToken => Production.Token;

    public void SetCurrent(Room room)
    {
        Current = room;
    }

    public void SwitchTo(Room target)
    {
        var past = Current;
        if (past && past != target)
            past.Leave();
        target.Enter();
        SetCurrent(target);
    }

    public async UniTask EnterThroughAsync(Room target, int entranceIdx, EntranceDir dir)
    {
        var past = Current;

        // 좌우 이동은 퇴장 걷기가 곧바로 속도를 이어받으므로, StopPlayer의 속도 정리(멈칫)를 한 번만 건너뛴다.
        bool walkOver = dir is EntranceDir.Left or EntranceDir.Right;
        if (walkOver)
            Production.RoomMoving = true;
        Production.StopPlayer();
        if (walkOver)
            Production.RoomMoving = false;
        Services.Get<IObjectPool>().DespawnActive<IProjectile>();
        Production.Restart();
        var ct = ProductToken;

        // 퇴장 연출: 페이드 아웃 전, 지난 방에서 진행 방향으로 더 걸어 나간다.
        // dir 은 새 방의 입구 방향이라 실제 진행 방향은 그 반대다.
        if (CurPlayer.NormalState is ENormalState.Idle or ENormalState.Move)
        {
            if (dir == EntranceDir.Left)
                CurPlayer.EntranceWalk_X(CurPlayer.transform.position.x + Room.ExitWalkOffsetX).Forget();
            else if (dir == EntranceDir.Right)
                CurPlayer.EntranceWalk_X(CurPlayer.transform.position.x - Room.ExitWalkOffsetX).Forget();
        }

        if (!await Fade(0f, 1f, EntranceFadeTime, ct))
            return;

        PlaceAtEntrance(target, entranceIdx, dir);
        CurPlayer.RoomMoveState();
        Services.Get<IRoomWorld>().FollowCamera.SetPos(CurPlayer.transform.position);
        SwitchTo(target);

        if (await UniTask.Delay(System.TimeSpan.FromSeconds(0.1f), cancellationToken: ct).SuppressCancellationThrow())
            return;

        CurPlayer.SetGravity(ConstValues.BasicGravity);
        CurPlayer.ZeroVelocity();
        fader.FadeAsync(1f, 0f, EntranceFadeTime).Forget();

        // 입장 연출: 도착 위치까지 걷거나, 위아래로 들어온다
        switch (dir)
        {
            case EntranceDir.Up:
                await CurPlayer.EntranceDown();
                break;
            case EntranceDir.Down:
                await CurPlayer.EntranceJump();
                break;
            default:
                await CurPlayer.EntranceWalk_X(target.EntranceArrival(dir, entranceIdx).x);
                break;
        }
        Production.ResumePlayer();
        CurPlayer.ClearLastPlatform();
        target.ResetEntranceColliders();

        target.PlayBgm();
        RefreshPlace(past, target);
    }

    public async UniTask TravelAsync(string roomId, ETravelArrival arrival)
    {
        var past = Current;
        var target = findRoom(roomId);
        if (!target)
        {
            Debug.LogWarning($"[RoomNavigator] 없는 방입니다: {roomId}");
            return;
        }

        bool isPortal = arrival == ETravelArrival.Portal;
        if (isPortal)
            past.PortalSound(false);
        else
            past.StopBgm();
        Production.StopPlayer();
        var ct = ProductToken;

        // 사라지는 이펙트
        if (!await Delay(TravelStepDelay, ct))
            return;
        CurPlayer.SpawnEffect(ConstValues.BangEffect, CurPlayer.CenterPos.position);
        CurPlayer.gameObject.SetActive(false);
        if (!await Delay(TravelStepDelay, ct))
            return;

        if (!await Fade(0f, 1f, TravelFadeTime, ct))
            return;

        CurPlayer.RoomMoveState();
        SwitchTo(target);
        if (isPortal)
            target.PortalSound(false);
        CurPlayer.transform.position = isPortal ? target.PortalArrival : target.SavePointArrival;

        Production.Restart();
        ct = ProductToken;
        if (!await Delay(TravelStepDelay, ct))
            return;
        if (!await Fade(1f, 0f, TravelFadeTime, ct))
            return;
        if (!await Delay(TravelStepDelay, ct))
            return;

        // 나타나는 이펙트
        CurPlayer.SpawnEffect(ConstValues.BangEffect, CurPlayer.CenterPos.position);
        CurPlayer.gameObject.SetActive(true);
        CurPlayer.ForceIdle();
        if (!isPortal)
            target.PlayBgm();
        if (!await Delay(TravelStepDelay, ct))
            return;

        if (isPortal)
            target.PortalSound(true);
        CurPlayer.SetGravity(ConstValues.BasicGravity);
        Production.ResumePlayer();
        CurPlayer.ClearLastPlatform();
        CurPlayer.Body.WakeUp();

        RefreshPlace(past, target);

        if (!isPortal)
        {
            progress.SavePoint = roomId;
            Services.Get<ISaveService>().Save();
        }
    }

    // 지역이 바뀌었으면 지역 이름을 다시 띄운다
    public static void RefreshPlace(Room past, Room target)
    {
        Services.Get<IRoomWorld>().ShowPlaceName();
        Services.Get<IHud>().HidePlaceName();
        if (past && past.PlaceId != target.PlaceId)
            Services.Get<IRoomNavigator>().AnnouncePlace();
    }

    private void PlaceAtEntrance(Room target, int idx, EntranceDir dir)
    {
        CurPlayer.transform.position = target.EntranceStart(dir, idx);
        switch (dir)
        {
            case EntranceDir.Left:
            case EntranceDir.Right:
                // 점프/스킬로 공중 진입 시, 검은 화면 동안 잔여 속도/중력으로 떠내려가지 않도록 고정.
                // (중력은 페이드 후 GravityChange(BasicGravity)에서 복원됨)
                CurPlayer.ZeroVelocity();
                CurPlayer.SetGravity(0);
                CurPlayer.ForceIdle();
                break;
            case EntranceDir.Up:
                CurPlayer.SetJumpState();
                CurPlayer.ZeroVelocity();
                CurPlayer.SetGravity(0);
                break;
            case EntranceDir.Down:
                CurPlayer.ForceJump();
                CurPlayer.ZeroVelocity();
                CurPlayer.SetGravity(0);
                break;
        }
    }

    // 다른 페이드가 이어받아도 이동은 계속한다. 연출 취소일 때만 멈춘다.
    private async UniTask<bool> Fade(float from, float to, float duration, CancellationToken ct)
    {
        await fader.FadeAsync(from, to, duration, ct);
        return !ct.IsCancellationRequested;
    }

    private static async UniTask<bool> Delay(float seconds, CancellationToken ct)
    {
        return !await UniTask.Delay(System.TimeSpan.FromSeconds(seconds), cancellationToken: ct).SuppressCancellationThrow();
    }

    public void AnnouncePlace()
    {
        if (Current)
            Services.Get<PlaceChannel>().RaiseEntered(Current.Place);
    }
}
