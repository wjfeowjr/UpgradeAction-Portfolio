// 광부 퀘스트 완료: 숨겨 둔 오브젝트가 나타나고 광부가 말한다 (Npc_Miner 가 부른다)
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class MinerQuestClearProduction
{
    public async UniTask PlayAsync(Room.Stage stage)
    {
        foreach (var custom in stage.Info.customObject)
            custom.isActive = true;

        Services.Get<ISaveService>().Save();
        stage.RestartToken();

        float delay1 = 2.0f;
        float delay2 = 1.0f;

        stage.UIOff();
        await stage.Fader.FadeAsync(0, 1, 0.25f);

        foreach (var customObject in stage.CustomObjects)
            customObject.gameObject.SetActive(true);

        if (!await Wait.Seconds(delay1, stage.Token))
            return;

        await stage.Fader.FadeAsync(1, 0, 0.25f);

        if (!await Wait.Seconds(delay2, stage.Token))
            return;

        var minerSpeechPos = stage.Npcs[0].SpeechPos.position;

        var speechFrame1 = stage.SpeechFrame1();
        speechFrame1.gameObject.SetActive(false);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10800));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10801));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10802));
        await stage.NextDialog(speechFrame1);

        stage.SpawnSpeechFrame(speechFrame1, minerSpeechPos, stage.Talk(10803));
        await stage.NextDialog(speechFrame1);

        stage.UIOn();
    }
}
