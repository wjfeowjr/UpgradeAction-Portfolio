// 연출 10: 암살자와 대결
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class AssassinBattleProduction : IRoomProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    public async UniTask Play(Room.Stage stage)
    {
        Services.Get<IPlayerParty>().Current.ForceProduct();
        stage.RestartToken();

        stage.UIOff();
        Services.Get<IBgmPlayer>().FadeOut();
        float productDelay = 1.0f;
        if (!await Wait.Seconds(productDelay, stage.Token))
            return;

        // 문 닫기
        stage.BossTileMapActive(true);

        float productDelay2 = 1.5f;
        if (!await Wait.Seconds(productDelay2, stage.Token))
            return;

        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Knife}", true);

        // 암살자 보스 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.Bosses[0].transform.position.x, stage.Bosses[0].transform.position.y), EMonsterType.Boss);
        // 대화하는 주체들
        Vector2 berserkerSpeechPos;
        Vector2 gunnerSpeechPos;
        Vector2 knifeSpeechPos;

        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker).GetComponent<Player_Berserker>();
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner).GetComponent<Player_Gunner>();
        var knife = stage.Bosses[0].GetComponent<Monster_Knife>();

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        if (stage.Info.roomProduct[0].count == 0)
        {
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            if (await Production.GatherParty(1.5f).SuppressCancellationThrow())
                return; 

            berserkerSpeechPos = berserker.SpeechPos.position;
            gunnerSpeechPos = gunner.SpeechPos.position;
            knifeSpeechPos = stage.Bosses[0].SpeechPos.position;

            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10500));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10501));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10502));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10503));
            await stage.NextDialog(speechFrame1);

            stage.Bosses[0].CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);
            stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10504));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10505));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10506));
            await stage.NextDialog(speechFrame1);

            // 게임 시작
            Production.DismissParty();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.Info.roomProduct[0].count += 1;
            Services.Get<ISaveService>().Save();
        }
        else
        {
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;
        }
        stage.UIOn();

        // 보스 죽음
        if(!await Wait.Until(() => stage.Bosses[0].IsDie, stage.Token))
            return;

        Production.ControlEnabled = false;
        Services.Get<IPlayerParty>().Current.ForceProduct();
        stage.StopBGM();
        if (!await Wait.Seconds(5.0f, stage.Token))
            return;

        stage.Bosses[0].EventStand();
        knifeSpeechPos = stage.Bosses[0].SpeechPos.position;
        stage.Bosses[0].CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);
        stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10507));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, knifeSpeechPos, stage.Talk(10508));
        await stage.NextDialog(speechFrame1);
        await knife.EventExit();

        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        // 문 열기
        stage.PlayBGM(stage.Data.bgm, true);
        stage.BossTileMapActive(false);
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
