// 대화 진행 (말풍선은 SpeechFrames 로 꺼낸다)
// 대화 묶음(Dialogue.json 의 choiceGroupId)의 줄을 표 순서대로 말풍선에 띄우고, 결정 키로 넘긴다.
// - 대화 키 조건(checkKey/checkKeyValue)이 맞지 않는 줄은 건너뛴다.
// - 줄마다: 말하는 사람 위 말풍선, 자세(poseCharacter/speechPose), 효과음, 화면 흔들림
// - 끝 이벤트(endEvent)가 있는 줄은 IDialogueEventRunner 에 넘긴다.
// - isEnd 인 줄에서 묶음이 끝난다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public interface IDialoguePlayer
{
    // 대화 묶음 하나. 끝 이벤트가 방 연출로 넘어갔으면 true (조작은 연출이 돌려준다)
    UniTask<bool> PlayGroup(string choiceGroupId, Npc owner, CancellationToken ct);

    // 한 줄 (말을 걸 때의 첫마디)
    UniTask PlayLine(string dialogueId, Npc owner, CancellationToken ct);
}

public class DialoguePlayer : IDialoguePlayer
{
    private const string Frame2 = "SpeechFrame2";
    private const string Frame3 = "SpeechFrame3";
    private const string DefaultFrame = "SpeechFrame1";

    private readonly GameTables tables;
    private readonly INpcDirectory npcs;
    private readonly INpcProgress npcProgress;
    private readonly IDialogueEventRunner events;
    private ILocalization localization;
    private readonly IMenuInput input;
    private readonly ISoundPlayer sound;
    private readonly ICameraShaker shaker;

    public DialoguePlayer(GameTables tables, INpcDirectory npcs, INpcProgress npcProgress, IDialogueEventRunner events,
                          IMenuInput input, ISoundPlayer sound, ICameraShaker shaker)
    {
        this.tables = tables;
        this.npcs = npcs;
        this.npcProgress = npcProgress;
        this.events = events;
        this.input = input;
        this.sound = sound;
        this.shaker = shaker;
    }

    // 언어 서비스는 쓸 때 찾는다
    private ILocalization Localization => localization ??= Services.Get<ILocalization>();

    public async UniTask<bool> PlayGroup(string choiceGroupId, Npc owner, CancellationToken ct)
    {
        bool handedOff = false;
        foreach (var line in tables.GetDialogueGroup(choiceGroupId))
        {
            if (!MatchesKey(line, owner))
                continue;

            if (!await Speak(line, owner, ct))
                return handedOff;

            if (!string.IsNullOrWhiteSpace(line.endEvent) && events.Run(line, owner))
                handedOff = true;

            if (line.isEnd)
                break;
        }
        return handedOff;
    }

    public async UniTask PlayLine(string dialogueId, Npc owner, CancellationToken ct)
    {
        var line = tables.GetDialogue(dialogueId);
        if (line == null)
        {
            Debug.LogWarning($"[DialoguePlayer] Dialogue.json 에 {dialogueId} 가 없습니다.");
            return;
        }
        await Speak(line, owner, ct);
    }

    private bool MatchesKey(DialogueData line, Npc owner)
    {
        if (string.IsNullOrWhiteSpace(line.checkKey))
            return true;
        return npcProgress.GetKey(owner.Id, line.checkKey) == line.checkKeyValue;
    }

    // 말풍선을 띄우고 결정 키를 기다린다. 취소되면 false.
    private async UniTask<bool> Speak(DialogueData line, Npc owner, CancellationToken ct)
    {
        PlayPoses(line);

        if (!string.IsNullOrWhiteSpace(line.sound))
            sound.Play(line.sound);

        var shake = TableParse.Vector2(line.cameraShake, context: line.id);
        if (shake != Vector2.zero)
            shaker.Shake(shake.x, shake.y, line.shakeTime);

        string frameId = line.speechFrame is Frame2 or Frame3 ? line.speechFrame : DefaultFrame;
        var frame = SpeechFrames.Spawn(frameId);
        var anchor = SpeechAnchor(line.speaker) ?? owner.SpeechPos;
        frame.SetPos(anchor.position);
        frame.Speech(Localization.GetTalk(line.talk));
        frame.NextObjectActive();

        // 말을 건 그 프레임의 결정 키로 바로 넘어가지 않게 한 프레임 쉰다
        bool done = await Wait.NextFrame(ct) && await Wait.Until(() => input.Submit, ct);
        frame.SpeechEnd();
        return done;
    }

    private Transform SpeechAnchor(string speaker)
    {
        var npc = npcs.Find(speaker);
        if (npc)
            return npc.SpeechPos;

        var player = FindPlayer(speaker);
        return player ? player.SpeechPos : null;
    }

    private void PlayPoses(DialogueData line)
    {
        var characters = TableParse.Split(line.poseCharacter);
        var poses = TableParse.Split(line.speechPose);
        for (int i = 0; i < characters.Length && i < poses.Length; i++)
        {
            Character character = npcs.Find(characters[i]);
            if (!character)
                character = FindPlayer(characters[i]);
            if (character)
                character.CustomAnimTrigger(ENormalState.Idle, poses[i], AnimNames.Idle);
        }
    }

    // 파티에 있는 그 캐릭터 (대화 연출에서는 대기 중인 캐릭터도 나와 있다)
    private static Player FindPlayer(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return null;
        var player = Services.Get<IPlayerPool>().Get(playerId);
        return player && player.gameObject.activeInHierarchy ? player : null;
    }
}
