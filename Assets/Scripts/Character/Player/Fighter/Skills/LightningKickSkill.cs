// 공중제비 차기: 앞으로 뛰어오르며 번개 발차기
// 특성: 킥 웨이브(발차기와 함께 충격파)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class LightningKickSkill : PlayerSkill
{
    private const float StartDelay = 0.2f;
    private const float AfterDelay = 0.3f;
    private const float LeapX = 3f;
    private const float LeapY = 6f;
    private const float LeapHeight = 2f;

    private readonly FighterAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public LightningKickSkill(FighterAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => FighterIds.LightningKick;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool kickWave = attributes.Has(Id, FighterIds.KickWave);

        host.SetState(ENormalState.Skill, Id, Id);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        host.Leap(host.FacingDir * LeapX, LeapY, LeapHeight, ct);
        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, Id);
        host.SpawnAttack(Id, anchors.LightningKick);
        if (kickWave)
            host.SpawnAttack(FighterIds.LightningKickWave, anchors.LightningKick);

        return await host.WaitAttack(AfterDelay, ct);
    }
}
