// 광산 열쇠로 문을 열 때: 대화 사이에 문이 열리고 싸움꾼이 합류한다
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class MineDoorProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    public async UniTask PlayAsync(Room.Stage stage, Func<UniTask> openAction)
    {
        stage.RestartToken();

        stage.UIOff();
        Services.Get<IPlayerParty>().Current.ForceProduct();

        if (await Production.GatherParty(1.5f).SuppressCancellationThrow())
            return; 

        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker);
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner);

        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        var berserkerSpeechPos = berserker.SpeechPos.position;
        var gunnerSpeechPos = gunner.SpeechPos.position;
        var fighterSpeechPos = stage.Npcs[0].SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10600));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10601));
        await stage.NextDialog(speechFrame1);

        await openAction();

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10602));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10603));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10604));
        await stage.NextDialog(speechFrame1);

        stage.Npcs[0].Flip(-1);
        stage.SpawnSpeechFrame(speechFrame1, fighterSpeechPos, stage.Talk(10605));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, fighterSpeechPos, stage.Talk(10606));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, fighterSpeechPos, stage.Talk(10607));
        await stage.NextDialog(speechFrame1);

        berserker.Flip(1);
        gunner.Flip(1);
        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10608));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10609));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10610));
        await stage.NextDialog(speechFrame1);

        stage.Npcs[0].SpawnEffect(ConstValues.BangEffect, stage.Npcs[0].CenterPos.position);
        stage.Npcs[0].gameObject.SetActive(false);

        // 싸움꾼 합류 및 저장
        Services.Get<IPlayerPool>().Join(ConstValues.Fighter);
        Services.Get<IRoomWorld>().FollowCamera.ResetTarget();
        Services.Get<IPlayerParty>().Current.Flip(-1);

        stage.UIOn();
        stage.Info.eventNpc[0].isActive = false;
        Production.DismissParty();

        Services.Get<IPopupService>().WarnAsync(stage.Talk(30214)).Forget();
        stage.UIOn();
    }
}
