// 끝 이벤트 GetSkill: 줄의 reward 스킬을 배우고 획득 알림 · 이펙트를 띄운다
public class GetSkillEvent : IDialogueEvent
{
    public string Id => "GetSkill";

    public void Run(DialogueData line, Npc owner)
    {
        new RoomRewards().Skill(line.reward);
    }
}
