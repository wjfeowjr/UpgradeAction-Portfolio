// 연출 4 · 9 · 12: 아레나 대전. Arena 가 스스로 진행하고(플레이어는 계속 조작), 끝까지 이기면 방 배경음으로 돌아가고 저장한다
using System;
using Cysharp.Threading.Tasks;   // SuppressCancellationThrow
using DG.Tweening;               // Transform.DOMove
using UnityEngine;
using Random = UnityEngine.Random;

public class ArenaProduction : IRoomProduction
{
    public async UniTask Play(Room.Stage stage)
    {
        stage.RestartToken();
        if (!await stage.Arenas[0].PlayAsync(stage.Token))
            return;

        stage.SetBgm(true);
        stage.Info.roomProduct[0].isFinish = true;
        Services.Get<ISaveService>().Save();
    }
}
