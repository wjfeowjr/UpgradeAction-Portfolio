// 연출 3: 세이브 포인트 발견
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class SavePointGuideProduction : IRoomProduction
{
    public async UniTask Play(Room.Stage stage)
    {
        Services.Get<IPlayerParty>().Current.ForceProduct();
        stage.RestartToken();

        stage.UIOff();
        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        var berserkerSpeechPos = Services.Get<IPlayerParty>().Current.SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10106));
        await stage.NextDialog(speechFrame1);

        RoomGuides.Show(3);
        stage.UIOn();
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
    }
}
