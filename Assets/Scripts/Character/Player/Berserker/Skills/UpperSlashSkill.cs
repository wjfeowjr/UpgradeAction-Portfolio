// 올려베기
// 특성: 신속한 베기(앞으로 돌진 후 베기), 연속 베기(후딜 중 한 번 더 누르면 추가타 + 도약), 검기(추가타에 검기)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class UpperSlashSkill : PlayerSkill
{
    private const float SlashDelay = 0.2f;
    private const float ComboInputStart = 0.2f; // 이 시점 이후에 입력이 있으면 추가타
    private const float ComboWindow = 0.2f;
    private const float BeamDelay = 0.1f;
    private const float SwiftDashSpeed = 20f;
    private const float SwiftDashLength = 4f;
    private const float SwiftMinLength = 1f;
    private const float LeapVelocity = 15f;
    private const float LeapHeight = 2.0f;

    private readonly BerserkerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly ISoundPlayer sound;

    public UpperSlashSkill(BerserkerAnchors anchors, ISkillAttributeQuery attributes, ISoundPlayer sound)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.sound = sound;
    }

    public override string Id => BerserkerIds.UpperSlash;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool swiftSlash = attributes.Has(Id, BerserkerIds.SwiftSlash);
        bool swordBeam = attributes.Has(Id, BerserkerIds.SwordBeam);
        bool comboSlash = attributes.Has(Id, BerserkerIds.ComboSlash);

        if (swiftSlash && !await SwiftDash(host, ct))
            return false;

        host.SetState(ENormalState.Skill, BerserkerIds.UpperSlash, BerserkerIds.UpperSlash);
        if (!await host.WaitAttack(SlashDelay, ct))
            return false;

        host.SpawnAttack(BerserkerIds.UpperSlash, anchors.UpperSlash);

        // 후딜 동안 스킬 키를 한 번 더 누르면 추가타
        float elapsed = 0;
        bool comboInput = false;
        while (elapsed < ComboWindow)
        {
            elapsed += Time.deltaTime * host.Stats.Current.attackSpeed;
            if (host.SkillPressed(Id))
                comboInput = true;

            if (!await Wait.NextFrame(ct))
                return false;

            if (!comboSlash || !comboInput || elapsed < ComboInputStart)
                continue;

            comboSlash = false;
            if (!await ComboAttack(host, swordBeam, ct))
                return false;
        }

        return true;
    }

    // 보는 방향으로 막히는 곳까지 돌진 (너무 가까우면 생략)
    private async UniTask<bool> SwiftDash(IPlayerSkillHost host, CancellationToken ct)
    {
        var dir = host.FacingDir > 0 ? Vector2.right : Vector2.left;
        var box = new Vector2(0.1f, host.PhysicsSize.y);
        var hit = Physics2D.BoxCast(host.PhysicsCenter, box, 0f, dir, SwiftDashLength, host.ChargeBlockMask);
        float length = hit.collider ? hit.distance : SwiftDashLength;

        if (length <= SwiftMinLength)
            return true;

        sound.Play(BerserkerIds.DashSound);
        host.SetState(ENormalState.Skill, BerserkerIds.UpperSlashSwift, BerserkerIds.UpperSlash);
        return await host.ChargeForward(SwiftDashSpeed, 1.0f, length, 1.0f, ct);
    }

    private async UniTask<bool> ComboAttack(IPlayerSkillHost host, bool swordBeam, CancellationToken ct)
    {
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.UpperSlashComboAttack);
        if (!await host.WaitAttack(SlashDelay, ct))
            return false;

        host.SpawnAttack(BerserkerIds.UpperSlashComboAttack, anchors.UpperSlashCombo);
        host.Leap(0, LeapVelocity, LeapHeight, ct);

        if (!await host.WaitAttack(BeamDelay, ct))
            return false;

        if (swordBeam)
            host.SpawnAttack(BerserkerIds.UpperSlashSwordBeam, anchors.UpperSlashCombo);

        return await Wait.Until(() => host.Body.linearVelocityY < 0.01f, ct);
    }
}
