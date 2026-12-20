// 연출 1: 최초 시작 (문이 열리고 버서커가 깨어난다, 태양이 달아난다)
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class OpeningProduction : IRoomProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;

    public async UniTask Play(Room.Stage stage)
    {
        // 연출 시작 전 세팅
        stage.RestartToken();

        stage.FirstStart = true;
        stage.RoomCustomObjects[1].SetActive(false);
        Services.Get<IHud>().SetVisible(false);

        CurPlayer.SetSprite(false);

        stage.Bosses[0].enabled = false;
        stage.Bosses[0].transform.position = stage.BossPos[0].position;
        stage.Bosses[0].gameObject.SetActive(true);
        stage.Bosses[0].Flip(-1);

        CurPlayer.SetSprite(false);

        // 에피소드 팝업부터 시작
        Production.ControlEnabled = false;
        if(!await Wait.Until(() => Services.Get<IGameSession>().InGame, stage.Token))
            return;

        stage.StopBGM();
        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.EpisodeStart}", true);
        if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
            return;

        Services.Get<IHud>().SetVisible(false);

        if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
            return;

        // 문 열기
        stage.PlaySound(ConstValues.DoorOpen);
        stage.RoomCustomObjects[0].SetActive(false);
        CurPlayer.SetSprite(true);
        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        // 문 닫기
        stage.PlaySound(ConstValues.DoorClose);
        stage.RoomCustomObjects[0].SetActive(true);
        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        var berserkerPos = CurPlayer.SpeechPos.position;
        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        var speechFrame2 = stage.SpeechFrame2();
        speechFrame2.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, berserkerPos, stage.Talk(10100));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerPos, stage.Talk(10101));
        await stage.NextDialog(speechFrame1);

        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Forest}", true);
        stage.PlaySound(ConstValues.PlayerScream);
        stage.CameraShake(0.1f, 0.4f, 1.0f);
        stage.SpawnSpeechFrame(speechFrame1, new Vector2(berserkerPos.x, berserkerPos.y + 0.5f), stage.Talk(10102));
        for (int i = 0; i < 2; i++)
        {
            CurPlayer.CustomJump(new Vector2(0, 6.0f));
            CurPlayer.CustomAnimTrigger(ENormalState.Jump, ConstValues.DialogJump);

            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;
        }

        await stage.NextDialog(speechFrame1);

        var sunPos = new Vector2(stage.Bosses[0].CenterPos.position.x - 2.0f, stage.Bosses[0].CenterPos.position.y);

        stage.SpawnSpeechFrame(speechFrame2, sunPos, stage.Talk(10103));
        await stage.NextDialog(speechFrame2);

        stage.PlaySound($"{ConstValues.MonsterSun}_{ConstValues.Laugh}");
        var sunMoveVector = new Vector2(stage.Bosses[0].transform.position.x + 7.5f, stage.Bosses[0].transform.position.y);
        stage.Bosses[0].transform.DOMove(sunMoveVector, 2.0f);
        if (!await Wait.Seconds(2.0f, stage.Token))
            return;
        stage.Bosses[0].gameObject.SetActive(false);

        if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
            return;

        // 게임 시작
        stage.RoomCustomObjects[1].SetActive(true);
        stage.UIOn();

        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.FirstStart = false;

        Services.Get<IRoomWorld>().ShowPlaceName();
        Services.Get<IRoomNavigator>().AnnouncePlace();
    }
}
