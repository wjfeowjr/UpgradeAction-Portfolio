// 방 · 아레나 · 보스 연출이 쓰는 몬스터 기능
// 이동 한계, 처치 골드 연출, 등장 문구 콜백, 컷신 등장, 사망 떨림, 해 · 달의 연출 폭발, 폭탄전차의 컷신 폭탄

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

public abstract partial class Monster
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private const float DieShakeRange = 0.05f;

    private Action<int, Vector2> goldEffect;
    private Action<string, EMonsterType> appearedCallback;

    public float LimitLeft
    {
        get => limitLeft;
        set { limitLeft = value; useMoveLimit = true; }
    }

    public float LimitRight
    {
        get => limitRight;
        set { limitRight = value; useMoveLimit = true; }
    }

    // 처치 골드 연출. 골드 자체는 Wallet 이 MonsterChannel 로 받는다.
    public void SetGoldAction(Action<int, Vector2> action) => goldEffect = action;

    partial void DeathReportedHook(int gold, Vector2 position) => goldEffect?.Invoke(gold, position);

    // 보스 체력은 조작이 시작된 뒤 HUD 에 띄운다 (일반 몬스터는 맞을 때 체력바가 뜬다)
    public void SpawnHpBar()
    {
        if (IsBoss)
            ShowBossHpAfterControl(this.GetCancellationTokenOnDestroy()).Forget();
    }

    private async UniTaskVoid ShowBossHpAfterControl(CancellationToken ct)
    {
        if (await UniTask.WaitUntil(() => Production.ControlEnabled, cancellationToken: ct).SuppressCancellationThrow())
            return;

        if (isDie || !gameObject.activeInHierarchy)
            return;

        ShowBossHp();
    }

    // 등장 연출이 끝나면 (이름, 종류) 로 알린다. 보스 등장 문구에 쓴다.
    public void Appear(Action<string, EMonsterType> onAppeared)
    {
        appearedCallback = onAppeared;
        Appear().Forget();
    }

    partial void AppearedHook(CancellationToken ct)
    {
        var callback = appearedCallback;
        appearedCallback = null;
        if (!ct.IsCancellationRequested)
            callback?.Invoke(DisplayName, monsterType);
    }

    // 연출 없이 바로 싸움을 시작한다 (컷신 뒤)
    public void EventAppear(Action<string, EMonsterType> onAppeared)
    {
        patternBook.ResetForAppear();
        IdleOrMove();
        immortal = false;
        if (IsBoss)
            ShowBossHp();
        onAppeared?.Invoke(DisplayName, monsterType);
    }

    // 꺼질 때까지 제자리에서 떤다 (보스 사망 연출)
    public void DieShake() => DieShakeRoutine(this.GetCancellationTokenOnDestroy()).Forget();

    private async UniTaskVoid DieShakeRoutine(CancellationToken ct)
    {
        Vector2 origin = transform.position;
        while (gameObject.activeSelf)
        {
            var offset = Random.Range(-DieShakeRange, DieShakeRange);
            transform.position = new Vector2(origin.x + offset, origin.y + offset);
            if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow())
                return;
        }
    }
}

// 해 · 달: 쓰러지면 멈춰 있고, 방 연출이 대사와 함께 터뜨린 뒤 DieExplosion 을 부른다
public abstract partial class CelestialBoss
{
    private bool WaitsForProduction => true;

    private CancellationTokenSource burstLoop;

    // count 번 터진다
    public async UniTask DieBomb(int count, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            Burst();
            if (!await Wait.Seconds(interval, LifetimeToken))
                return;
        }
    }

    // DieExplosion 까지 계속 터진다
    public void DieBomb()
    {
        burstLoop?.Cancel();
        burstLoop = CancellationTokenSource.CreateLinkedTokenSource(LifetimeToken);
        BurstLoop(burstLoop.Token).Forget();
    }

    // 대사 없이 끝낼 때: 몸 곳곳이 터진 뒤 폭발한다
    public void SunDie() => DieRoutine(LifetimeToken).Forget();

    public override void DieExplosion()
    {
        burstLoop?.Cancel();
        burstLoop = null;
        ReportDeath();
        if (faceSpin)
            faceSpin.enabled = false;
        if (faceReduction)
            faceReduction.enabled = false;
        base.DieExplosion();
    }

    private async UniTaskVoid BurstLoop(CancellationToken ct)
    {
        while (true)
        {
            Burst();
            if (!await Wait.Seconds(0.12f, ct))
                return;
        }
    }

    private void Burst()
    {
        FlashHit();
        if (Profile.DyingMiniEffect != null)
            SpawnHitEffect(Profile.DyingMiniEffect, 1.0f, 1.5f);
    }
}

public partial class Monster_Bomb
{
    // 컷신에서 NPC 들에게 폭탄을 던진다
    public void EventThrowBomb(Npc[] targets)
    {
        if (targets == null)
            return;

        EventThrowBomb(Array.ConvertAll(targets, npc => npc.transform)).Forget();
    }
}
