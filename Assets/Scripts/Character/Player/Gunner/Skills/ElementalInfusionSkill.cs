// 속성 주입: 방향키로 속성을 골라 몸에 두른다 (← 얼음, ↑ 번개, → 불)
// 제한 시간 안에 고르지 않으면 무작위. 이후 스킬 · 평타에 속성이 붙는다.
// 특성: 마무리 폭발(버프가 끝날 때 속성 폭발), 강한 원소(추가 버프)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ElementalInfusionSkill : PlayerSkill
{
    private const float ChoiceTime = 3.0f;
    private const float AfterDelay = 0.3f;

    // Skill.json 의 buffName / buffValue 순서
    private const int IceIndex = 0;
    private const int LightningIndex = 1;
    private const int FireIndex = 2;

    private readonly GunnerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly ISoundPlayer sound;
    private readonly IKeyBindingService keys;

    public ElementalInfusionSkill(GunnerAnchors anchors, ISkillAttributeQuery attributes, ISoundPlayer sound, IKeyBindingService keys)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.sound = sound;
        this.keys = keys;
    }

    public override string Id => GunnerIds.ElementalInfusion;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        var state = host.GetSkillState(Id);
        if (state == null)
            return true;

        bool finishingExplosion = attributes.Has(Id, GunnerIds.FinishingExplosion);

        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        host.SetState(ENormalState.Skill, GunnerIds.ElementalInfusion, GunnerIds.ElementalInfusion);
        host.SpawnEffect(GunnerIds.Flash, host.CenterPos);
        sound.Play(GunnerIds.Laugh);

        var selectObject = host.SpawnEffect(GunnerIds.ElementalInfusionSelect, anchors.ElementalInfusion);
        var select = selectObject ? selectObject.GetComponent<Gunner_ElementalInfusionSelect>() : null;
        if (select)
            select.SetText(KeyName(InputNames.MoveLeft), KeyName(InputNames.MoveUp), KeyName(InputNames.MoveRight));

        string element = null;
        float elapsed = 0;
        while (element == null)
        {
            element = ReadChoice(host);
            if (element != null)
                break;

            if (!await Wait.NextFrame(ct))
            {
                if (selectObject)
                    selectObject.SetActive(false);
                return false;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= ChoiceTime)
                element = RandomElement();
        }

        string burstId = $"{GunnerIds.ElementalInfusion}_{element}";
        System.Action onEnd = finishingExplosion ? () => host.SpawnAttack(burstId, host.CenterPos) : null;

        int index = IndexOf(element);
        if (index < state.buffNames.Count && index < state.buffValues.Count)
            host.AddBuff(state.buffNames[index], state.buffValues[index], state.buffTime, state.buffCount, onEnd);

        if (selectObject)
            selectObject.SetActive(false);

        host.SpawnAttack(burstId, host.CenterPos);
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, GunnerIds.ElementalInfusion);

        // 강한 원소
        foreach (var buff in attributes.GetBuffs(Id))
            host.AddBuff(buff.buffId, buff.buffValue, buff.buffTime, 0);

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 키보드 바인딩의 표시 이름 (InputNames 의 액션 이름)
    private string KeyName(string actionName)
    {
        int index = keys.FindBindingIndex(actionName, InputNames.KeyboardScheme);
        return index < 0 ? string.Empty : keys.GetDisplayString(actionName, index);
    }

    private static string ReadChoice(IPlayerSkillHost host)
    {
        if (host.LeftPressed)
            return GunnerElement.Ice;
        if (host.UpPressed)
            return GunnerElement.Lightning;
        if (host.RightPressed)
            return GunnerElement.Fire;
        return null;
    }

    private static string RandomElement() => Random.Range(0, 3) switch
    {
        0 => GunnerElement.Ice,
        1 => GunnerElement.Lightning,
        _ => GunnerElement.Fire,
    };

    private static int IndexOf(string element) => element switch
    {
        GunnerElement.Ice => IceIndex,
        GunnerElement.Lightning => LightningIndex,
        _ => FireIndex,
    };
}
