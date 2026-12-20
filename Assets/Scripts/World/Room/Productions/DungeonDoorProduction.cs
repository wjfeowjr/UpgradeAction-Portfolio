// 던전 열쇠로 문을 열 때: 버서커와 거너의 대화 사이에 문이 열린다
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class DungeonDoorProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    public async UniTask PlayAsync(Room.Stage stage, Func<UniTask> openAction)
    {
        stage.RestartToken();

        stage.UIOff();
        Services.Get<IPlayerParty>().Current.ForceProduct();

        if (await Production.GatherParty(-1.5f).SuppressCancellationThrow())
            return; 

        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker);
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner);

        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        var berserkerSpeechPos = berserker.SpeechPos.position;
        var gunnerSpeechPos = gunner.SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10400));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10401));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10402));
        await stage.NextDialog(speechFrame1);

        await openAction();

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10403));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10404));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10405));
        await stage.NextDialog(speechFrame1);

        Production.DismissParty();
        stage.UIOn();
    }
}
