// 연출 11: 광부를 만남
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class MinerMeetProduction : IRoomProduction
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    public async UniTask Play(Room.Stage stage)
    {
        stage.RestartToken();
        stage.UIOff();
        Services.Get<IPlayerParty>().Current.ForceProduct();

        float productDelay1 = 2.0f;
        float productDelay2 = 1.5f;

        if(!await Wait.Until(() => Services.Get<IPlayerParty>().Current.LandingState == ELandingState.Ground, stage.Token))
            return;

        if (await Production.GatherParty(1.5f).SuppressCancellationThrow())
            return; 

        var berserker = Services.Get<IPlayerPool>().Get(ConstValues.Berserker);
        var gunner = Services.Get<IPlayerPool>().Get(ConstValues.Gunner);
        var fighter = Services.Get<IPlayerPool>().Get(ConstValues.Fighter);

        var berserkerSpeechPos = berserker.SpeechPos.position;
        var gunnerSpeechPos = gunner.SpeechPos.position;
        var fighterSpeechPos = fighter.SpeechPos.position;

        var miner = stage.Npcs[0];
        var minerSpeechPos = stage.Npcs[0].SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10700));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10701));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10702));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10703));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10704));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, gunnerSpeechPos, stage.Talk(10705));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, fighterSpeechPos, stage.Talk(10706));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10707));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10708));
        await stage.NextDialog(speechFrame1);

        // 입구 보여줌, 카메라 위치 조정
        var obstacle = stage.ShortcutObjects[2].GetComponent<Shortcut_Obstacle>();
        Services.Get<IRoomWorld>().FollowCamera.SetTarget(obstacle.DestroyPos.transform);

        if (!await Wait.Seconds(productDelay1, stage.Token))
            return;

        Services.Get<IRoomWorld>().FollowCamera.ResetTarget();

        if (!await Wait.Seconds(productDelay2, stage.Token))
            return;

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10709));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10710));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10711));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, berserkerSpeechPos, stage.Talk(10712));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10713));
        await stage.NextDialog(speechFrame1);

        var itemName1 = Services.Get<ILocalization>().GetItemTalk(ConstValues.SteelPlate);
        var itemName2 = Services.Get<ILocalization>().GetItemTalk(ConstValues.IronWheel);
        var itemName3 = Services.Get<ILocalization>().GetItemTalk(ConstValues.MiniBooster);
        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, string.Format(stage.Talk(10714), itemName1, itemName2, itemName3));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10715));
        await stage.NextDialog(speechFrame1);

        // 연출 종료
        Production.DismissParty();
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
        stage.UIOn();
    }
}
