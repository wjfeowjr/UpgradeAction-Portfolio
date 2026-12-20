// 빅샷: 잠시 겨눈 뒤 큰 한 발을 쏘고 반동으로 밀린다

using System.Threading;
using Cysharp.Threading.Tasks;

public class BigShotSkill : PlayerSkill
{
    private const float AimDelay = 0.5f;
    private const float AfterDelay = 0.5f;
    private const float ReboundForce = 6.0f;

    private readonly GunnerAnchors anchors;
    private readonly ISoundPlayer sound;

    public BigShotSkill(GunnerAnchors anchors, ISoundPlayer sound)
    {
        this.anchors = anchors;
        this.sound = sound;
    }

    public override string Id => GunnerIds.BigShot;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        host.SetState(ENormalState.Skill, GunnerIds.BigShot, GunnerIds.BigShotReady);
        sound.Play(GunnerIds.Laugh);
        host.SpawnEffect(GunnerIds.Flash, host.CenterPos);
        if (!await host.WaitAttack(AimDelay, ct))
            return false;

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, GunnerIds.BigShot);
        host.SpawnAttack(GunnerIds.BigShot, anchors.BigShot);
        host.Rebound(ReboundForce);

        return await host.WaitAttack(AfterDelay, ct);
    }
}
