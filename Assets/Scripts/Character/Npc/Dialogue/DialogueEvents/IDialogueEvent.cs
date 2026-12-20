// 대화 끝 이벤트 하나 (Dialogue.json 의 endEvent)
// 새 이벤트는 이 인터페이스를 구현한 파일 하나를 만들고 GameBootstrap 에서 DialogueEventRunner 에 넘기면 된다.
public interface IDialogueEvent
{
    // Dialogue.json 의 endEvent 값
    string Id { get; }
    void Run(DialogueData line, Npc owner);
}
