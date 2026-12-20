// 방 · 연출과 맞닿는 플레이어 기능
// - 조작 허용 (연출 · 팝업), 새 판 초기화, 회복 지점
// - 방 이동 연출 (걷기 · 점프 · 내려오기), 에피소드 이동
// - 마지막으로 밟은 마커 (함정 리스폰 위치), 함정 리스폰 무적
// - 상호작용 트리거 (InteractionController · Npc 는 IPlayerInteractable 이 아니다)

using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Tilemaps;

public abstract partial class Player
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    [Header("마지막으로 밟은 마커 (함정 리스폰 위치)")]
    [SerializeField] private bool hasLastMarker;
    [SerializeField] private Vector2 lastMarkerPosition;

    // 함정 피격 리스폰 연출 중 — ignoreImmortal 공격(함정 포함)도 막는 완전 무적
    private bool trapRespawning;

    private bool controlEnabled = true;

    // 입력을 받을지: 연출 중에는 IProductionFlow 가, 팝업이 열려 있으면 PopupCanvas 가 막는다
    public bool ControlEnabled
    {
        get => controlEnabled && Services.TryGet<IProductionFlow>(out var production) && production.ControlEnabled
               && !(Services.TryGet<IPopupService>(out var popups) && popups.BlocksInput);
        set => controlEnabled = value;
    }

    // 전투 중인지 (타이틀 · 씬 전환 중에는 방향 입력도 받지 않는다)
    public bool InGame => Services.TryGet<IGameSession>(out var session) && session.InGame;

    public override string DisplayName => Services.Get<ILocalization>().GetTalk(tables.GetPlayer(CharacterId)?.talk ?? 0);

    public bool TrapRespawning
    {
        get => trapRespawning;
        set => trapRespawning = value;
    }

    #region 새 판 · 회복 · 교체

    // 새 판을 시작할 때: 테이블 값으로 되돌리고 쿨타임을 채운다
    public void ResetForRun()
    {
        immortal = false;
        trapRespawning = false;
        InitFromTable();
        skillBook.ResetCooldowns();
    }

    // 방의 회복 지점. 체력 HUD 는 HealthChanged 로 갱신된다
    public void RefillHp() => Heal(stats.Current.maxHp);

    partial void ReceiveChangeDataHook(Player previous)
    {
        hasLastMarker = previous.hasLastMarker;
        lastMarkerPosition = previous.lastMarkerPosition;
    }

    #endregion

    #region 방 이동 · 연출

    public void RoomMoveState()
    {
        StandHitBox();
        HideDashFrame();
        ClearIgnorePlatform();
        ClearSpawned(ESpawnTrack.Attack);

        // 플레이어는 방 이동으로 비활성화되지 않으므로 첫 피격 가이드 대기를 여기서 끊는다
        CancelDamageGuide();
    }

    public void SetJumpState()
    {
        StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
        SetLandingState(ELandingState.Air);
    }

    public async UniTask EntranceJump()
    {
        CancelMotion();
        StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
        SetLandingState(ELandingState.Air);

        float limitY = transform.position.y + 2;
        body.linearVelocity = new Vector2(body.linearVelocityX, 20);

        var ct = action.Restart();
        while (transform.position.y < limitY)
        {
            if (!await Wait.NextFixed(ct))
                return;
        }
        body.linearVelocity = new Vector2(body.linearVelocityX, 6.0f);

        while (landingState != ELandingState.Ground)
        {
            if (!await Wait.NextFixed(ct))
                return;
        }
    }

    public async UniTask EntranceDown()
    {
        var ct = action.Source != null ? action.Source.Token : action.Restart();
        while (normalState != ENormalState.Idle)
        {
            if (!await Wait.NextFixed(ct))
                return;
        }
    }

    // 좌우 방 이동 연출용 걷기. 방향 입력을 건드리지 않아, 키를 누르고 있으면 연출 뒤에도 이동이 이어진다.
    public async UniTask EntranceWalk_X(float targetX)
    {
        // 잔여 속도를 유지해 이동 중 진입 시 멈칫이 생기지 않게 한다
        CancelMotion(zeroVelocity: false);
        var ct = action.Restart();

        bool toRight = transform.position.x < targetX;
        Vector2 moveDir = toRight ? Vector2.right : Vector2.left;
        Flip(toRight ? 1 : -1);

        StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

        while (toRight ? transform.position.x < targetX : transform.position.x > targetX)
        {
            if (normalState == ENormalState.Idle)
                StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

            body.linearVelocity = new Vector2(moveDir.x * stats.Current.moveSpeed, body.linearVelocityY);
            if (!await Wait.NextFixed(ct))
                return;
        }

        transform.position = new Vector2(targetX, transform.position.y);
        StopVelocity_X();
    }

    // 연출용 이동: movePos 까지 걸어간 뒤 finishDir 쪽을 본다
    public async UniTask EpisodeMove(Vector2 movePos, float speed, int finishDir)
    {
        input.StopMove();
        var ct = action.Restart();

        Stop();
        if (!await Wait.Until(() => normalState == ENormalState.Idle, ct))
            return;

        StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

        bool toRight = transform.position.x < movePos.x;
        Vector2 dir = toRight ? Vector2.right : Vector2.left;
        Flip(toRight ? 1 : -1);

        while (Math.Abs(transform.position.x - movePos.x) > 0.1f)
        {
            if (normalState == ENormalState.Idle)
                StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

            body.linearVelocity = new Vector2(dir.x * speed, body.linearVelocityY);
            if (!await Wait.NextFixed(ct))
                return;
        }
        if (!await Wait.NextFixed(ct))
            return;

        Flip(finishDir);
        Stop();
        StopVelocity_X();
    }

    // 마지막으로 밟은 마커의 중앙. 없으면 현재 위치.
    public Vector2 GetLastMarkerPosition()
    {
        if (!hasLastMarker)
        {
            GameLog.Info("[Player] 밟은 마커가 없습니다.");
            return transform.position;
        }

        return lastMarkerPosition;
    }

    #endregion

    #region 트리거 (상호작용 · 마커)

    private void OnTriggerStay2D(Collider2D col)
    {
        if (Production.ControlEnabled)
        {
            var controller = TouchedInteraction(col);
            if (controller && !controller.IsPlayerTouch)
            {
                controller.SpawnInteractionObject();
                controller.IsPlayerTouch = true;
            }
        }

        // Mark 태그 타일맵 위에 있으면 발 밑 셀을 마지막 마커로 기록한다
        if (col.CompareTag(ConstValues.Mark))
        {
            var tilemap = col.GetComponent<Tilemap>();
            if (!tilemap)
                return;

            Vector3 samplePos = transform.position;
            samplePos.y -= 0.1f;
            Vector3Int cell = tilemap.WorldToCell(samplePos);

            // 콜라이더 영역의 빈 칸은 제외
            if (tilemap.GetTile(cell) != null)
            {
                lastMarkerPosition = new Vector2(tilemap.GetCellCenterWorld(cell).x, transform.position.y);
                hasLastMarker = true;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D col)
    {
        if (!Services.Get<IGameSession>().InGame)
            return;

        var controller = TouchedInteraction(col);
        if (controller)
        {
            controller.ReduceInteractionObject();
            controller.IsPlayerTouch = false;
        }
    }

    // 상호작용 오브젝트는 자기가 InteractionController 이고, NPC 는 컴포넌트로 들고 있다
    private static InteractionController TouchedInteraction(Collider2D col)
    {
        if (col.CompareTag(ConstValues.Interaction))
            return col.GetComponent<InteractionController>();

        if (col.CompareTag(ConstValues.Npc))
        {
            var npc = col.GetComponent<Npc>();
            return npc ? npc.Interaction : null;
        }

        return null;
    }

    #endregion
}
