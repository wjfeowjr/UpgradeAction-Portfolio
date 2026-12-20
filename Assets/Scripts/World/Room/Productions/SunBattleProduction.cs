// 연출 6: 태양과 대결
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class SunBattleProduction : IRoomProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;

    public async UniTask Play(Room.Stage stage)
    {
        CurPlayer.ForceProduct();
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

        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Sun}", true);
        // 태양 보스 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.BossPos[0].transform.position.x, stage.BossPos[0].transform.position.y + 3.5f), EMonsterType.Boss);

        // 대화하는 주체들
        Vector2 berserkerSpeechPos;
        Vector2 sunSpeechPos;
        Vector2 moonSpeechPos;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        var speechFrame2 = stage.SpeechFrame2();
        speechFrame2.gameObject.SetActive(false);

        if (stage.Info.roomProduct[0].count == 0)
        {
            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;

            berserkerSpeechPos = CurPlayer.SpeechPos.position;
            sunSpeechPos = new Vector2(stage.Bosses[0].CenterPos.position.x - 2.0f, stage.Bosses[0].CenterPos.position.y);

            CurPlayer.CustomAnimTrigger(ENormalState.Idle, ConstValues.DialogPose);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10107));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10108));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10109)); 
            await stage.NextDialog(speechFrame2);

            // 게임 시작
            CurPlayer.CustomAnimTrigger(ENormalState.Idle, ConstValues.Idle);
            stage.Info.roomProduct[0].count += 1;
            Services.Get<ISaveService>().Save();
        }
        else
        {
            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;
        }
        stage.UIOn();

        if(!await Wait.Until(() => stage.Bosses[0].IsDie, stage.Token))
            return;

        if (stage.Info.roomProduct[0].count == 1)
        {
            stage.UIOff();

            // 이 부분 강제이동으로 변경
            stage.Bosses[0].CancelMotion();
            stage.Bosses[0].transform.DOMove(stage.BossPos[0].position, 0.5f);
            if (!await Wait.Seconds(0.5f, stage.Token))
                return;
            stage.Bosses[0].Flip(-1);

            // 전투 잔여 동작(공격 후딜·피격 회복 등) 코루틴을 강제 정리 —
            // 남은 코루틴의 CancelMotion이 EpisodeMove의 토큰을 끊어 이동이 중단되거나(위치·방향 미적용),
            // Idle 복구가 유실되어 WaitUntil이 무한 대기(소프트락)하는 것을 방지
            CurPlayer.ForceProduct();
            if(await CurPlayer.EpisodeMove(stage.CustomMovePos[0].position, CurPlayer.Stats.Current.moveSpeed, 1).SuppressCancellationThrow())
                return;

            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            CurPlayer.ForceIdle();
            sunSpeechPos = new Vector2(stage.Bosses[0].CenterPos.position.x - 2.0f, stage.Bosses[0].CenterPos.position.y);

            stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10110)); 
            await stage.NextDialog(speechFrame2);

            stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10111)); 
            await stage.NextDialog(speechFrame2);
        }

        // BGM 끄기
        stage.StopBGM();

        if (stage.Info.roomProduct[0].count == 1)
        {
            berserkerSpeechPos = CurPlayer.SpeechPos.position;
            sunSpeechPos = new Vector2(stage.Bosses[0].CenterPos.position.x - 2.0f, stage.Bosses[0].CenterPos.position.y);

            stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10112));
            await stage.Bosses[0].GetComponent<Monster_Sun>().DieBomb(1, 0);
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10113));
            await stage.Bosses[0].GetComponent<Monster_Sun>().DieBomb(2, 0.3f);
            await stage.Bosses[0].GetComponent<Monster_Sun>().DieBomb(2, 0.2f);
            stage.Bosses[0].DieShake();
            await stage.Bosses[0].GetComponent<Monster_Sun>().DieBomb(10, 0.1f);
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            stage.Bosses[0].DieExplosion();
            speechFrame2.SpeechEnd();

            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10114));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10115));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10116));
            await stage.NextDialog(speechFrame1);
        }
        else
        {
            Production.StopPlayer();
            stage.Bosses[0].GetComponent<Monster_Sun>().SunDie();
            if (!await Wait.Until(() => !stage.Bosses[0].gameObject.activeSelf, stage.Token))
                return;
        }

        var cameraPos = Services.Get<IRoomWorld>().FollowCamera.transform.position;
        var fadePos = new Vector3(cameraPos.x, cameraPos.y, 0);
        var fadeBg = Services.Get<IObjectPool>().Spawn(ConstValues.FadeBg, fadePos).GetComponent<FadeSystem>();
        fadeBg.SetParameter(0, 1.0f, 1.5f, false);
        await fadeBg.Fade(false);
        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        if (stage.Info.roomProduct[0].count == 1)
        {
            berserkerSpeechPos = CurPlayer.SpeechPos.position;

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10117));
            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10118));
        }

        Services.Get<IRoomWorld>().SetBackground(ConstValues.BgForestNight, false);

        fadeBg.SetParameter(1.0f, 0.0f, 1.5f, true);
        await fadeBg.Fade(false);
        fadeBg.gameObject.SetActive(false);
        Services.Get<IBgmPlayer>().Resume();
        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Sun}", true);

        // 달 보스 소환
        stage.SpawnBoss(stage.Bosses[1], new Vector2(stage.BossPos[0].transform.position.x, stage.BossPos[0].transform.position.y + 3.5f), EMonsterType.Boss);

        if (stage.Info.roomProduct[0].count == 1)
        {
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            berserkerSpeechPos = CurPlayer.SpeechPos.position;
            moonSpeechPos = new Vector2(stage.Bosses[1].CenterPos.position.x - 2.0f, stage.Bosses[1].CenterPos.position.y);

            await stage.NextDialog(speechFrame1);

            stage.SpawnSpeechFrame(speechFrame2, moonSpeechPos, stage.Talk(10119)); 
            await stage.NextDialog(speechFrame2);

            stage.SpawnSpeechFrame(speechFrame2, moonSpeechPos, stage.Talk(10120)); 
            await stage.NextDialog(speechFrame2);

            stage.Info.roomProduct[0].count += 1;
            Services.Get<ISaveService>().Save();
        }
        else
        {
            if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
                return;
        }
        stage.UIOn();

        if (!await Wait.Until(() => stage.Bosses[1].IsDie, stage.Token))
            return;

        stage.UIOff();
        stage.RestartToken();
        stage.Bosses[1].CancelMotion();
        stage.Bosses[1].transform.DOMove(stage.BossPos[0].position, 0.5f);
        if (!await Wait.Seconds(0.5f, stage.Token))
            return;

        moonSpeechPos = new Vector2(stage.Bosses[1].CenterPos.position.x - 2.0f, stage.Bosses[1].CenterPos.position.y);

        stage.Bosses[1].Flip(-1);
        // 전투 잔여 동작(공격 후딜·피격 회복 등) 코루틴을 강제 정리 —
        // 남은 코루틴의 CancelMotion이 EpisodeMove의 토큰을 끊어 이동이 중단되거나(위치·방향 미적용),
        // Idle 복구가 유실되어 WaitUntil이 무한 대기(소프트락)하는 것을 방지
        CurPlayer.ForceProduct();
        if (await CurPlayer.EpisodeMove(stage.CustomMovePos[0].position, CurPlayer.Stats.Current.moveSpeed, 1).SuppressCancellationThrow())
            return;

        stage.PlaySound($"{ConstValues.Scream}12");
        stage.Bosses[1].DieShake();
        stage.Bosses[1].GetComponent<Monster_Moon>().DieBomb();

        stage.SpawnSpeechFrame(speechFrame2, moonSpeechPos, stage.Talk(10122));
        await stage.NextDialog(speechFrame2);

        stage.SpawnSpeechFrame(speechFrame2, moonSpeechPos, stage.Talk(10123));
        await stage.NextDialog(speechFrame2);

        stage.Bosses[1].DieExplosion();
        Services.Get<IBgmPlayer>().Stop();
        if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
            return;

        fadeBg.gameObject.SetActive(true);
        fadeBg.SetParameter(0, 1.0f, 1.5f, false);
        await fadeBg.Fade(false);
        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        Services.Get<IRoomWorld>().SetBackground(ConstValues.BgForest, true);

        berserkerSpeechPos = CurPlayer.SpeechPos.position;

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10124)); 
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10125)); 
        await stage.NextDialog(speechFrame1);

        stage.PlayBGM(stage.Data.bgm, true);
        stage.PlaySound(ConstValues.ChickenCock);
        fadeBg.SetParameter(1.0f, 0.0f, 1.5f, true);
        await fadeBg.Fade(false);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10126)); 
        await stage.NextDialog(speechFrame1);

        stage.PlaySound(ConstValues.RewardPage);
        stage.Npcs[0].gameObject.SetActive(true);
        stage.Npcs[0].transform.localScale = new Vector3(-1, 1, 1);
        var npcArrivePos = stage.Npcs[0].transform.position;
        stage.Npcs[0].gameObject.transform.position = new Vector2(stage.Npcs[0].transform.position.x, stage.Npcs[0].transform.position.y + 3.5f);
        await stage.Npcs[0].EpisodeMove_Y(npcArrivePos, stage.Bosses[0].Stats.Current.moveSpeed);
        sunSpeechPos = stage.Npcs[0].SpeechPos.position;

        stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10127)); 
        await stage.NextDialog(speechFrame2);

        stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10128)); 
        await stage.NextDialog(speechFrame2);

        stage.SpawnSpeechFrame(speechFrame2, sunSpeechPos, stage.Talk(10129)); 
        await stage.NextDialog(speechFrame2);

        // 태양/달 보스 격파 기록. 유저당 0/1 퍼널 지표라 세이브를 새로 파거나 재도전해도 1로 유지된다.
        Services.Get<ISteamStats>().SetStat(ConstValues.StatKilledSun, 1);
        Services.Get<ISteamStats>().SetStat(ConstValues.StatKilledMoon, 1);
        Services.Get<ISteamStats>().StoreStats();

        // 문 열기
        stage.BossTileMapActive(false);
        stage.Info.roomProduct[0].isFinish = true;
        stage.Info.eventNpc[0].isActive = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
