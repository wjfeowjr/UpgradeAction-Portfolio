// 스킬이 쓰는 서비스 묶음
// Player 가 Awake 에서 만들어 CreateSkills 에 넘기고, 각 스킬은 자기가 쓰는 것만 생성자로 받는다.
// 플레이어와 무관한 서비스를 IPlayerSkillHost 로 전달하지 않기 위해 따로 둔다.

public sealed class SkillServices
{
    public ISkillAttributeQuery Attributes { get; }
    public IGameFlow Flow { get; }
    public ISoundPlayer Sound { get; }
    public IKeyBindingService Keys { get; }

    public SkillServices(ISkillAttributeQuery attributes, IGameFlow flow, ISoundPlayer sound, IKeyBindingService keys)
    {
        Attributes = attributes;
        Flow = flow;
        Sound = sound;
        Keys = keys;
    }
}
