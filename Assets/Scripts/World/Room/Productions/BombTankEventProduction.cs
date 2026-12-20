// 광부 대화의 끝 이벤트 BossEvent1: 폭탄전차를 만난다. 광부의 방에서 시작해 왼쪽 방(next)으로 이어진다
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class BombTankEventProduction : IRoomProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    public async UniTask Play(Room.Stage stage)
    {
        stage.RestartToken();

        float delay1 = 1.0f;
        float delay2 = 1.0f;
        float delay3 = 5.0f;
        float delay4 = 2.0f;
        float delay5 = 0.5f;
        float delay6 = 4.0f;

        var shortCutObject = stage.ShortcutObjects[2];
        var obstacle = shortCutObject.GetComponent<Shortcut_Obstacle>();

        var miner = stage.Npcs[0];
        var minerFirstPos = miner.transform.position;
        var trolley = stage.CustomObjects[0];

        stage.UIOff();

        await stage.Fader.FadeAsync(0, 1, 0.25f);

        // 카메라 위치 조정
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(stage.EventCameraPos[0].transform);
        trolley.transform.position = new Vector2(obstacle.DestroyPos.position.x + 3.0f, miner.transform.position.y);
        trolley.SetAnimationTrigger(ConstValues.Ride);
        miner.transform.position = new Vector2(obstacle.DestroyPos.position.x + 7.0f, miner.transform.position.y);
        miner.Flip(-1);
        var minerSpeechPos = stage.Npcs[0].SpeechPos.position;

        if (!await Wait.Seconds(delay1, stage.Token))
            return;

        await stage.Fader.FadeAsync(1, 0, 0.25f);

        if (!await Wait.Seconds(delay2, stage.Token))
            return;

        var berserkerSpeechPos = trolley.CustomTransforms[0].position;
        var gunnerSpeechPos = trolley.CustomTransforms[1].position;
        var fighterSpeechPos = trolley.CustomTransforms[2].position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10900));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10901));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, fighterSpeechPos, stage.Talk(10902));
        await stage.NextDialog(speechFrame1);

        miner.CustomAnimTrigger(ENormalState.Idle, ConstValues.Point);
        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10903));
        await stage.NextDialog(speechFrame1);

        // 지진이 일어나는데 아무 일도 안 일어남
        trolley.SetAnimationTrigger(ConstValues.Ready);
        stage.PlaySound(ConstValues.MonsterBigGhostEarthQuake);
        stage.CameraShake(0.3f, 0.3f, 3.0f);
        if (!await Wait.Seconds(delay3, stage.Token))
            return;

        trolley.SetAnimationTrigger(ConstValues.Fail);
        if (!await Wait.Seconds(delay4, stage.Token))
            return;

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10904));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10905));
        if (!await Wait.Seconds(delay5, stage.Token))
            return;

        Services.Get<IPlayerParty>().Current.SpawnEffect(ConstValues.TrolleyExplosion, trolley.CustomTransforms[3].position);
        trolley.SetAnimationTrigger(ConstValues.Start);

        var trolleyArrivePos = new Vector2(obstacle.DestroyPos.position.x - 10.0f, trolley.transform.position.y);
        Tween moveTween = trolley.transform.DOMove(trolleyArrivePos, 0.3f).SetEase(Ease.Linear);
        miner.CustomAnimTrigger(ENormalState.Idle, ConstValues.Afraid);
        stage.PlaySound(ConstValues.PlayerScream);
        if(!await Wait.Until(() => trolley.transform.position.x < obstacle.DestroyPos.position.x, stage.Token))
            return;

        // 여기서 저장, 광차 삭제, 숏컷 삭제, Npc대화 변경
        trolley.gameObject.SetActive(false);
        foreach (var custom in stage.Info.customObject)
            custom.isActive = false;
        obstacle.BreakAndOpen();

        if (!await Wait.Seconds(delay6, stage.Token))
            return;

        miner.CustomAnimTrigger(ENormalState.Idle, ConstValues.Good);
        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10906));
        if (!await Wait.Seconds(delay4, stage.Token))
            return;

        await stage.Fader.FadeAsync(0, 1, 0.25f);

        speechFrame1.SpeechEnd();
        miner.transform.position = minerFirstPos;
        moveTween.Kill();

        Next(stage.LeftRoom[0].ProductionStage, stage.Room).Forget();
    }

    // 왼쪽 방의 연출 (pastRoom: 떠나온 광부의 방)
    private async UniTaskVoid Next(Room.Stage stage, Room pastRoom)
    {
        stage.RestartToken();

        float delay1 = 1.0f;
        float delay2 = 1.0f;
        float delay3 = 5.0f;
        float delay4 = 6.0f;
        float delay5 = 4.0f;
        float delay6 = 2.0f;
        float delay7 = 0.3f;
        float delay8 = 4.0f;
        float delay9 = 5.0f;
        float delay10 = 1.0f;

        await stage.EventRoomMove(pastRoom);
        foreach (var productTrigger in stage.ProductTriggers)
            productTrigger.gameObject.SetActive(false);

        // 문 닫기
        stage.BossTilemap.gameObject.SetActive(true);

        // 폭탄전차 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.Bosses[0].transform.position.x, stage.Bosses[0].transform.position.y), EMonsterType.Boss, false);
        stage.Bosses[0].Flip(-1);
        var monsterBomb = stage.Bosses[0].GetComponent<Monster_Bomb>();

        // 광부들 소환
        foreach (var person in stage.Npcs)
        {
            person.gameObject.SetActive(true);
            person.CustomAnimTrigger(ENormalState.Idle, ConstValues.Afraid, ConstValues.Afraid);
        }

        // 카메라 위치 조정
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(stage.EventCameraPos[0].transform);

        if (!await Wait.Seconds(delay1, stage.Token))
            return;

        await stage.Fader.FadeAsync(1, 0, 0.25f);

        if (!await Wait.Seconds(delay2, stage.Token))
            return;

        var miner = stage.Npcs[0];
        var minerSpeechPos = stage.Npcs[0].SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        var speechFrame2 = stage.SpeechFrame2();
        speechFrame2.gameObject.SetActive(false);

        var speechFrame3 = stage.SpeechFrame3();
        speechFrame3.gameObject.SetActive(false);

        var strongFrame = stage.StrongFrame();
        strongFrame.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10907));
        await stage.NextDialog(speechFrame1);

        stage.PlaySound($"{monsterBomb.Stats.Current.id}_{ConstValues.Pattern}");
        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10908));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10909));
        monsterBomb.EventThrowBomb(stage.Npcs);
        if (!await Wait.Seconds(delay3, stage.Token))
            return;

        stage.PlaySound($"{monsterBomb.Stats.Current.id}_{ConstValues.Pattern}");
        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10910));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        stage.SpawnSpeechFrame(speechFrame2, monsterBomb.SpeechPos2.position, stage.Talk(10911));
        await stage.NextDialog(speechFrame2);
        speechFrame2.SpeechEnd();

        stage.PlaySound($"{monsterBomb.Stats.Current.id}_{ConstValues.Pattern}");
        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10912));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        // 이벤트 쿵쿵
        monsterBomb.EventSmashGround();
        stage.SpawnSpeechFrame(strongFrame, new Vector2(monsterBomb.SpeechPos2.position.x - 2.0f, monsterBomb.SpeechPos2.position.y + 1.0f), stage.Talk(10913));

        if (!await Wait.Seconds(delay4, stage.Token))
            return;

        strongFrame.SpeechEnd();

        stage.PlaySound(ConstValues.MonsterBigGhostEarthQuake);
        stage.CameraShake(0.3f, 0.3f, 3.0f);
        if (!await Wait.Seconds(delay5, stage.Token))
            return;

        monsterBomb.Flip(1);
        // 카메라 위치 조정
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(stage.EventCameraPos[1].transform);
        if (!await Wait.Seconds(delay6, stage.Token))
            return;

        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10914));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        // 광차 등장
        stage.PlaySound(ConstValues.TrolleyStart);
        var trolley = stage.CustomObjects[0];
        trolley.gameObject.SetActive(true);
        trolley.SetAnimationTrigger(ConstValues.Start);
        var trolleyArrivePos = new Vector2(monsterBomb.transform.position.x, trolley.transform.position.y);
        Tween moveTween = trolley.transform.DOMove(trolleyArrivePos, delay7).SetEase(Ease.Linear);
        if (!await Wait.Seconds(delay7, stage.Token))
            return;

        trolley.gameObject.SetActive(false);
        // 항상 광전사가 맨 앞에 있어야 함
        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker).GetComponent<Player_Berserker>();
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner).GetComponent<Player_Gunner>();
        var fighter = Services.Get<IPlayerPool>().Get(ConstValues.Fighter).GetComponent<Player_Fighter>();

        var centerPos = monsterBomb.CenterPos.position;

        berserker.transform.position = centerPos;
        gunner.transform.position = centerPos;
        fighter.transform.position = centerPos;

        berserker.gameObject.SetActive(true);
        gunner.gameObject.SetActive(true);
        fighter.gameObject.SetActive(true);

        berserker.Flip(-1);
        gunner.Flip(-1);
        fighter.Flip(-1);

        // 쾅!
        Production.StandLock = true;
        stage.PlaySound($"{monsterBomb.Stats.Current.id}_{ConstValues.Die}");
        stage.PlaySound($"{ConstValues.Player}_{ConstValues.Scream}");
        Services.Get<IPlayerParty>().Current.SpawnEffect(ConstValues.TrolleyExplosion, centerPos);
        monsterBomb.Airborne(-2, 12, true);
        berserker.Airborne(3, 14, true);
        gunner.Airborne(4, 15, true);
        fighter.Airborne(2, 12, true);

        if (!await Wait.Seconds(delay8, stage.Token))
            return;

        // 카메라 위치 조정
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(stage.EventCameraPos[0].transform);
        if (!await Wait.Seconds(delay6, stage.Token))
            return;

        miner.CustomAnimTrigger(ENormalState.Idle, ConstValues.Point);
        stage.SpawnSpeechFrame(strongFrame, new Vector2(miner.SpeechPos.position.x, miner.SpeechPos.position.y + 2.0f), stage.Talk(10915));
        await stage.NextDialog(strongFrame);
        strongFrame.SpeechEnd();

        // 광부들이 도망감
        stage.PlaySound($"{ConstValues.Scream}6");
        stage.CameraShake(0.1f, 0.1f, 3.0f);
        var arrivePos = new Vector2(stage.RightPlayerPos[0].position.x + 3.0f, stage.Npcs[0].transform.position.y);
        foreach (var person in stage.Npcs)
        {
            float second = Random.Range(0.1f, 0.2f);
            float speed = Random.Range(7.0f, 9.0f);
            person.EpisodeMove_X(arrivePos, speed, 1).Forget();
            if (!await Wait.Seconds(second, stage.Token))
                return;
        }
        if (!await Wait.Seconds(delay9, stage.Token))
            return;

        foreach (var person in stage.Npcs)
            person.gameObject.SetActive(false);

        // 카메라 위치 조정
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(stage.EventCameraPos[1].transform);
        if (!await Wait.Seconds(delay6, stage.Token))
            return;

        berserker.EventStand();
        gunner.EventStand();
        fighter.EventStand();

        if (!await Wait.Seconds(delay10, stage.Token))
            return;

        stage.SpawnSpeechFrame(speechFrame1, fighter.SpeechPos.position, stage.Talk(10916));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        monsterBomb.EventStand();
        monsterBomb.EventExplosion();

        if (!await Wait.Seconds(delay10, stage.Token))
            return;

        stage.PlaySound($"{monsterBomb.Stats.Current.id}_{ConstValues.Pattern}");
        stage.SpawnSpeechFrame(speechFrame1, monsterBomb.SpeechPos.position, stage.Talk(10917));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        stage.PlaySound($"{monsterBomb.Stats.Current.id}_laugh");
        stage.SpawnSpeechFrame(speechFrame3, monsterBomb.SpeechPos2.position, stage.Talk(10918));
        await stage.NextDialog(speechFrame3);
        speechFrame3.SpeechEnd();

        stage.SpawnSpeechFrame(speechFrame1, fighter.SpeechPos.position, stage.Talk(10919));
        await stage.NextDialog(speechFrame1);
        speechFrame1.SpeechEnd();

        moveTween.Kill();
        Production.DismissParty();
        Services.Get<IRoomWorld>().FollowCamera.ResetTarget();
        Services.Get<IBgmPlayer>().FadeOut();
        if (!await Wait.Seconds(delay10, stage.Token))
            return;

        Production.StandLock = false;
        stage.PlayBGM($"{ConstValues.BGM}_{ConstValues.Bomb}", true);
        Production.ControlEnabled = true;
        stage.Bosses[0].EventAppear(stage.SpawnBossMessage);
        stage.UIOn();

        if(!await Wait.Until(() => stage.Bosses[0].IsDie, stage.Token))
            return;

        stage.StopBGM();
        if (!await Wait.Seconds(5.0f, stage.Token))
            return;

        // 문 열기
        stage.PlayBGM(stage.Data.bgm, true);
        stage.BossTileMapActive(false);
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
