// 수류탄
// 특성: 멈출 수 없는 투척(멀리 곧게 던짐), 정신나간 폭탄광(모인 스택만큼 한꺼번에 던짐), 폭발 시 파편 추가

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class GrenadeSkill : PlayerSkill
{
    private const float StartDelay = 0.1f;
    private const float AfterDelay = 0.15f;
    private static readonly Vector2 UnstoppableForce = new Vector2(10, 9);
    private const float MadBomberSpreadX = 4.0f;
    private const float MadBomberSpreadY = 2.0f;

    private readonly GunnerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly ISoundPlayer sound;

    public GrenadeSkill(GunnerAnchors anchors, ISkillAttributeQuery attributes, ISoundPlayer sound)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.sound = sound;
    }

    public override string Id => GunnerIds.Grenade;

    // 폭탄광은 쿨타임 대신 모인 스택을 한 번에 다 쓴다
    public override bool UsesCooldown(IPlayerSkillHost host) => !attributes.Has(Id, GunnerIds.MadBomber);

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool unstoppable = attributes.Has(Id, GunnerIds.UnstoppableThrow);
        bool madBomber = attributes.Has(Id, GunnerIds.MadBomber);
        var cooldown = host.GetSkillState(Id)?.cooldown;

        host.SetState(ENormalState.Skill, GunnerIds.Grenade, GunnerIds.Grenade);
        host.Body.linearVelocity = new Vector2(0, host.Body.linearVelocityY);

        string element = GunnerElement.Current(host, true);

        int count = 1;
        if (madBomber && cooldown != null)
        {
            count = cooldown.stack;
            if (count == cooldown.maxStack)
            {
                sound.Play(GunnerIds.Laugh);
                host.SpawnEffect(GunnerElement.Flash(element), host.CenterPos);
            }
        }

        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        string objectId = GunnerElement.With(GunnerIds.GrenadeObject, element);
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, GunnerIds.Grenade);

        for (int i = 0; i < count; i++)
        {
            var obj = host.SpawnAttack(objectId, anchors.Grenade);
            var grenade = obj ? obj.GetComponent<Grenade>() : null;
            if (!grenade)
                continue;

            AddFragments(host, grenade, objectId, element);

            if (unstoppable)
            {
                grenade.SetForceRange(UnstoppableForce, UnstoppableForce);
                grenade.Throw();
            }

            if (madBomber && i > 0)
                grenade.ThrowSpread(MadBomberSpreadX, MadBomberSpreadY);
        }

        if (madBomber && cooldown != null)
        {
            cooldown.stackCurrent = 0;
            cooldown.stack = 0;
        }

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 특성: 폭발할 때 파편을 흩뿌린다
    private void AddFragments(IPlayerSkillHost host, Grenade grenade, string objectId, string element)
    {
        foreach (var addObject in attributes.GetAddObjects(objectId))
        {
            if (addObject.addObjectId != AttributeIds.ExplosionObject)
                continue;

            string fragmentId = GunnerElement.With(addObject.objectId, element);
            for (int j = 0; j < addObject.objectCount; j++)
                grenade.AddSpawnObject(fragmentId);
        }
    }
}
