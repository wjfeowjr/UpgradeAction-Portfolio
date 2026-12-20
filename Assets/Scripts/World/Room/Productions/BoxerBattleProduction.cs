// 연출 8: 거대 권투맨 대결
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class BoxerBattleProduction : IRoomProduction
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

        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Charge}", true);

        // 거대권투 보스 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.Bosses[0].transform.position.x, stage.Bosses[0].transform.position.y), EMonsterType.HiddenBoss);

        // 대화하는 주체들
        Vector2 berserkerSpeechPos;
        Vector2 gunnerSpeechPos;
        Vector2 chargeSpeechPos;

        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker).GetComponent<Player_Berserker>();
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner).GetComponent<Player_Gunner>();
        var chargeMonster = stage.Bosses[0].GetComponent<Monster_BigCharge>();

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        if (stage.Info.roomProduct[0].count == 0)
        {
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            if (await Production.GatherParty(-1.5f).SuppressCancellationThrow())
                return; 

            berserkerSpeechPos = berserker.SpeechPos.position;
            gunnerSpeechPos = gunner.SpeechPos.position;
            chargeSpeechPos = stage.Bosses[0].SpeechPos.position;

            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.SpawnSpeechFrame(speechFrame1, chargeSpeechPos, stage.Talk(10300));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, chargeSpeechPos, stage.Talk(10301));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10302));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10303));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10304));
            await stage.NextDialog(speechFrame1);

            // 음악 끊기고 정적 + 권투맨 표정변화
            speechFrame1.gameObject.SetActive(false);
            stage.StopBGM();
            chargeMonster.CustomAnimTrigger(ENormalState.Idle, ConstValues.Upset1);
            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;

            // 권투맨 표정변화2
            chargeMonster.CustomAnimTrigger(ENormalState.Idle, ConstValues.Upset2);
            stage.SpawnSpeechFrame(speechFrame1, chargeSpeechPos, stage.Talk(10305));
            await stage.NextDialog(speechFrame1);

            // 권투맨 준비자세
            stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Charge}", true);
            stage.PlaySound(ConstValues.PlayerScream);
            stage.CameraShake(0.3f, 0.4f, 1.0f);
            chargeMonster.CustomAnimTrigger(ENormalState.Idle, ConstValues.FightPose2);
            stage.SpawnSpeechFrame(speechFrame1, chargeSpeechPos, stage.Talk(10306));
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

        chargeSpeechPos = stage.Bosses[0].SpeechPos2.position;
        stage.SpawnSpeechFrame(speechFrame1, chargeSpeechPos, stage.Talk(10307));
        if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
            return;
        speechFrame1.gameObject.SetActive(false);

        // 문 열기
        stage.PlayBGM(stage.Data.bgm, true);
        stage.BossTileMapActive(false);
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
