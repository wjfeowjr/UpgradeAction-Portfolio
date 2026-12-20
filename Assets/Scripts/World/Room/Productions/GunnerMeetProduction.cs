// 연출 7: 거너를 만남
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class GunnerMeetProduction : IRoomProduction
{
    public async UniTask Play(Room.Stage stage)
    {
        Services.Get<IPlayerParty>().Current.ForceProduct();
        stage.RestartToken();
        stage.UIOff();

        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        var berserkerSpeechPos = Services.Get<IPlayerParty>().Current.SpeechPos.position;
        var gunnerSpeechPos = stage.Npcs[0].SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.Npcs[0].Flip(-1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10200));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10201));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10202));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10203));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10204));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10205));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10206));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10207));
        await stage.NextDialog(speechFrame1);

        stage.Npcs[0].SpawnEffect(ConstValues.BangEffect, stage.Npcs[0].CenterPos.position);
        stage.Npcs[0].gameObject.SetActive(false);

        // 2인 캐릭터 설정 및 저장
        Services.Get<IPlayerPool>().Join(ConstValues.Gunner);
        Services.Get<IRoomWorld>().FollowCamera.ResetTarget();
        RoomGuides.Show(5);

        stage.UIOn();
        stage.Info.roomProduct[0].isFinish = true;
        stage.Info.eventNpc[0].isActive = false;
        Services.Get<ISaveService>().Save();
    }
}
