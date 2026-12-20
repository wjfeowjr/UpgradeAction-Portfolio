// 연출 13 · 14: 보스방 (13 스톤골렘, 14 폭탄전차). 문이 닫히고 보스가 나오며, 쓰러뜨리면 문이 열린다
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class BossRoomProduction : IRoomProduction
{
    private readonly string bgm;
    private readonly EMonsterType monsterType;

    public BossRoomProduction(string bgm, EMonsterType monsterType)
    {
        this.bgm = bgm;
        this.monsterType = monsterType;
    }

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

        stage.PlayBGM($"{ConstValues.BGM}_{bgm}", true);

        // 보스 소환
        stage.SpawnBoss(stage.Bosses[0], new Vector2(stage.Bosses[0].transform.position.x, stage.Bosses[0].transform.position.y), monsterType);

        if (!await Wait.Seconds(stage.DialogDelay1, stage.Token))
            return;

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
