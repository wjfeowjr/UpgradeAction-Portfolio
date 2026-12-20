// 보상을 처음 얻었을 때 띄우는 안내 (보상과 알림은 RoomRewards 가 이미 줬다)
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public static class FirstPickupGuide
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private static Player CurPlayer => Services.Get<IPlayerParty>().Current;

    public static async UniTaskVoid Skill(Room.Stage stage)
    {
        if (!Services.Get<IPlayRecord>().HasSeen(EFirstGuide.GetSkill))
        {
            Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.GetSkill);
            Production.StopPlayer();
            CurPlayer.ForceProduct();

            stage.RestartToken();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            RoomGuides.Show(2);
            stage.UIOn();
        }
    }

    public static async UniTaskVoid AttributePoint(Room.Stage stage)
    {
        if (!Services.Get<IPlayRecord>().HasSeen(EFirstGuide.GetAttribute))
        {
            Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.GetAttribute);
            Production.StopPlayer();
            CurPlayer.ForceProduct();

            stage.RestartToken();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            RoomGuides.Show(6);
            stage.UIOn();
            Production.ResumePlayer();
        }
    }

    public static async UniTaskVoid Potion(Room.Stage stage)
    {
        string getMessage = stage.Talk(30217);

        if (Services.Get<IPlayRecord>().HasSeen(EFirstGuide.GetPotion))
        {
            Services.Get<IPopupService>().WarnAsync(getMessage).Forget();
        }
        else
        {
            Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.GetPotion);
            Production.StopPlayer();
            CurPlayer.ForceProduct();
            await Services.Get<IPopupService>().WarnAsync(getMessage);

            stage.RestartToken();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            RoomGuides.Show(1);
            stage.UIOn();
            Production.ResumePlayer();
        }
    }

    public static async UniTaskVoid Relic(Room.Stage stage)
    {
        if (!Services.Get<IPlayRecord>().HasSeen(EFirstGuide.GetRelic))
        {
            Services.Get<IPlayRecord>().MarkSeen(EFirstGuide.GetRelic);
            Production.StopPlayer();
            CurPlayer.ForceProduct();

            stage.RestartToken();
            if (!await Wait.Seconds(stage.DialogDelay2, stage.Token))
                return;

            RoomGuides.Show(4);
            stage.UIOn();
            Production.ResumePlayer();
        }
    }
}
