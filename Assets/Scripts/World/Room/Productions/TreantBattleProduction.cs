// 연출 5: 트리엔트와 대결
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class TreantBattleProduction : IRoomProduction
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

        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Tree}", true);

        // 트리엔트 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.Bosses[0].transform.position.x, stage.Bosses[0].transform.position.y), EMonsterType.HiddenBoss);

        if (!await Wait.Seconds(4.0f, stage.Token))
            return;

        if (stage.Info.roomProduct[0].count == 0)
        {
            // 대화하는 주체들
            Vector2 berserkerSpeechPos;
            Vector2 gunnerSpeechPos;
            Vector2 treeSpeechPos;

            var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker).GetComponent<Player_Berserker>();
            var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner).GetComponent<Player_Gunner>();
            var tree = stage.Bosses[0].GetComponent<Monster_Tree>();

            var speechFrame1 = stage.SpeechFrame1();
            speechFrame1.gameObject.SetActive(false);

            if (await Production.GatherParty(1.5f).SuppressCancellationThrow())
                return; 

            berserkerSpeechPos = berserker.SpeechPos.position;
            gunnerSpeechPos = gunner.SpeechPos.position;
            treeSpeechPos = stage.Bosses[0].SpeechPos.position;

            stage.Bosses[0].CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            // 화난 포즈
            berserker.CustomAnimTrigger(ENormalState.Idle, ConstValues.DialogPose);
            stage.PlaySound(ConstValues.PlayerScream);
            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10250));
            await stage.NextDialog(speechFrame1);

            // 우워얽 포즈
            stage.Bosses[0].CustomAnimTrigger(ENormalState.Idle, ConstValues.DialogPose);
            stage.CameraShake(0.3f, 0.3f, 1.0f);
            stage.PlaySound($"{ConstValues.MonsterTree}_{ConstValues.Voice}1");
            stage.SpawnSpeechFrame(speechFrame1, treeSpeechPos, stage.Talk(10251));
            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;

            stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10252));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10253));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10254));
            await stage.NextDialog(speechFrame1);

            berserker.CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);
            stage.Bosses[0].CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);

            // 게임 시작
            Production.DismissParty();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.Info.roomProduct[0].count += 1;
            Services.Get<ISaveService>().Save();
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

        // 연출이 있다면 이곳에 넣기

        // 문 열기
        stage.PlayBGM(stage.Data.bgm, true);
        stage.BossTileMapActive(false);
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
