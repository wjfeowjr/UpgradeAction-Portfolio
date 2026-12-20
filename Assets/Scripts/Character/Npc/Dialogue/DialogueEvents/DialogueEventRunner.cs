// 대화 끝 이벤트 실행: 그 줄의 대화 키를 켜고, endEvent 에 맞는 이벤트를 실행한 뒤 저장한다.
// 등록되지 않은 이벤트(BossEvent1 등)는 지금 방의 연출에 넘긴다. 그때는 연출이 조작을 돌려준다.

using System.Collections.Generic;

public interface IDialogueEventRunner
{
    // 방 연출로 넘겼으면 true
    bool Run(DialogueData line, Npc owner);
}

public class DialogueEventRunner : IDialogueEventRunner
{
    private readonly INpcProgress npcProgress;
    private readonly ISaveService saves;
    private readonly Dictionary<string, IDialogueEvent> eventById = new Dictionary<string, IDialogueEvent>();

    public DialogueEventRunner(INpcProgress npcProgress, ISaveService saves, params IDialogueEvent[] events)
    {
        this.npcProgress = npcProgress;
        this.saves = saves;
        foreach (var dialogueEvent in events)
            eventById[dialogueEvent.Id] = dialogueEvent;
    }

    public bool Run(DialogueData line, Npc owner)
    {
        if (!string.IsNullOrWhiteSpace(line.checkKey))
            npcProgress.SetKey(owner.Id, line.checkKey, true);

        if (!eventById.TryGetValue(line.endEvent, out var dialogueEvent))
        {
            // 방 연출 (Room.PlayRoomEndEvent)
            Services.Get<IRoomNavigator>().Current.PlayRoomEndEvent(line.endEvent);
            return true;
        }

        dialogueEvent.Run(line, owner);
        if (saves.Current != null)
            saves.Save();
        return false;
    }
}
