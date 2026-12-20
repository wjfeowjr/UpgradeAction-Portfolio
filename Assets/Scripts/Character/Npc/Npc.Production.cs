// 방 · 연출이 쓰는 NPC 기능: 상호작용 연결, 연출 이동

using UnityEngine;
using Cysharp.Threading.Tasks;

public partial class Npc
{
    // Room.InfoSetting 이 방에 들어올 때 부른다
    public void SetInteractionAction() => Interaction.SetInteractionAction(StartDialogue, 30016, InputNames.MoveUp);
    public void ResetGreeting() => greeted = false;

    protected virtual void StartDialogue() => Talk().Forget();

    // 연출 이동
    public async UniTask EpisodeMove_X(Vector2 movePos, float speed, int finishDir)
    {
        Stop();
        StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

        float dir = transform.position.x < movePos.x ? 1f : -1f;
        transform.localScale = dir > 0 ? defaultScale : reverseScale;

        var ct = action.Restart();
        while (Mathf.Abs(transform.position.x - movePos.x) > 0.1f)
        {
            if (normalState == ENormalState.Idle)
                StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

            body.linearVelocity = new Vector2(dir * speed, body.linearVelocityY);
            if (!await Wait.NextFixed(ct))
                return;
        }

        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        if (finishDir != 0)
            transform.localScale = finishDir > 0 ? defaultScale : reverseScale;
        Stop();
        StopVelocity_X();
    }

    public async UniTask EpisodeMove_Y(Vector2 movePos, float speed)
    {
        Stop();
        StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

        float dir = transform.position.y < movePos.y ? 1f : -1f;

        var ct = action.Restart();
        while (Mathf.Abs(transform.position.y - movePos.y) > 0.1f)
        {
            if (normalState == ENormalState.Idle)
                StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

            body.linearVelocity = new Vector2(body.linearVelocityX, dir * speed);
            if (!await Wait.NextFixed(ct))
                return;
        }
        transform.position = new Vector2(transform.position.x, movePos.y);

        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        Stop();
        StopVelocity_Y();
    }
}
