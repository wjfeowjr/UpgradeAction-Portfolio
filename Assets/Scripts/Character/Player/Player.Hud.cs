// 플레이어 HUD 연출과 가이드
// - 대시 준비 HUD 이펙트 (피격 리액션 뒤 대시를 쓸 수 있으면 반짝인다)
// - 첫 피격 회피 가이드

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract partial class Player
{
    // 최초 피격 가이드 대기 중 — 짧은 시간에 연속 피격 시 중복 실행을 막는다
    private bool damageGuideRunning;
    private CancellationTokenSource damageGuideWait;

    partial void AfterTakeDamageHook()
    {
        DamageEscapeGuide().Forget();
    }

    // 피격 리액션 뒤 대시를 쓸 수 있으면 대시 HUD 를 반짝인다
    partial void OnHitReactionHook()
    {
        ShowDashReadyAfterDelay().Forget();
    }

    partial void OnRecoveredHook() => HideDashFrame();
    partial void OnDashStartHook() => HideDashFrame();
    partial void OnDieHook() => HideDashFrame();

    #region HUD

    private static IHud Hud => Services.TryGet<IHud>(out var hud) ? hud : null;

    private async UniTaskVoid ShowDashReadyAfterDelay()
    {
        // 에어본 직후 대시 지연(dashDelay)이 끝난 뒤
        if (!await Wait.Seconds(DashDelayTime, LifetimeToken))
            return;

        if (Production.ControlEnabled && !isDie && IsCanSkill(DashSkillId))
            Hud?.ShowDashReady();
    }

    private void HideDashFrame()
    {
        Hud?.HideDashFrame();
    }

    // 첫 피격 회피 가이드 (한 번만)
    private async UniTaskVoid DamageEscapeGuide()
    {
        if (damageGuideRunning || Services.Get<IPlayRecord>().HasSeen(EFirstGuide.Damaged))
            return;

        damageGuideRunning = true;

        // 피격 리액션이 행동 토큰을 취소하므로, 꺼질 때와 방 이동에서만 끊기는 토큰을 쓴다
        damageGuideWait?.Dispose();
        damageGuideWait = CancellationTokenSource.CreateLinkedTokenSource(LifetimeToken);
        if (!await Wait.Seconds(0.5f, damageGuideWait.Token))
        {
            damageGuideRunning = false;
            return;
        }

        // 함정 피격이면 리스폰 연출 뒤 안전 발판으로 옮겨지므로 가이드를 띄우지 않는다
        if (trapRespawning)
        {
            damageGuideRunning = false;
            return;
        }

        Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.Damaged);
        RoomGuides.Show(7);
        Services.Get<ISaveService>().Save();
    }

    #endregion

    private void CancelDamageGuide() => damageGuideWait?.Cancel();
}
