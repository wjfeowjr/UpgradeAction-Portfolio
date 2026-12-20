// 공격이 대상에 닿았을 때의 규칙
// 처리 순서:
//   투사체 파괴 → 진영 → 무적 → 셰이크 → 반격 → 피해 → 감전 추가 피해 → 피격 이펙트
//   → 자원 획득 → 사망 → 중복 방지 → 무력화 → 디버프 → (함정 리스폰) → 피격 리액션

using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class HitResolver
{
    private const float DamageRandomMin = 0.95f;
    private const float DamageRandomMax = 1.05f;
    private const float ShockBonusRate = 0.1f;
    private const float BurnPowerRate = 0.2f;
    private const float BurnTickInterval = 0.5f;
    private const float HitEffectMinScale = 0.5f;

    private readonly ICameraShaker shaker;
    private readonly IComboRecorder combo;

    public HitResolver(ICameraShaker shaker, IComboRecorder combo)
    {
        this.shaker = shaker;
        this.combo = combo;
    }

    public void Resolve(Attack attack, Collider2D col)
    {
        var info = attack.Info;
        var caster = attack.Caster;

        if (info.destroyProjectile && TryDestroyProjectile(caster, col))
            return;

        var target = col.GetComponent<Character>();
        if (!target)
            return;

        // 진영이 먼저다. 판정 안에 있는 시전자 본인 때문에 무적 대기가 걸리면 안 된다.
        if (!IsEnemy(caster, target))
            return;

        if (!IsHittable(target, info))
        {
            // 무적 대상이 판정 안으로 들어오면 무적이 풀릴 때까지 판정을 꺼 둔다.
            // 지속형 공격은 모든 대상, 단발 공격은 플레이어 대상만
            // (단발 공격이 무적 몬스터 하나 때문에 다른 몬스터를 못 때리는 것을 막는다)
            if (!info.ignoreImmortal && (target.Immortal || target.Dodge) &&
                (info.duplicate || target.Faction == Faction.Player))
                attack.WaitForImmortal(target);
            return;
        }

        bool isTrapAttack = !caster;
        if (caster && caster.Faction == Faction.Player)
            target.FlashHit();

        shaker.Shake(info.hitShake.x, info.hitShake.y, info.shakeTime);

        if (TryCounter(attack, target))
            return;

        bool critical = RollCritical(caster, info);
        int damage = ApplyDamage(caster, info, target, critical, isTrapAttack);

        if (!isTrapAttack)
            ApplyShockBonus(target, damage, critical);

        // 몬스터에게 피해를 주면 콤보가 오른다 (함정 피해 제외)
        if (!isTrapAttack && damage > 0 && target.Faction == Faction.Monster)
            combo.Add();

        if (target.Stats.Current.shield > 0)
            target.SpawnHitEffect(CombatIds.ShieldAppearEffect, HitEffectMinScale);
        else if (!string.IsNullOrWhiteSpace(info.hitEffectId))
            target.SpawnHitEffect(info.hitEffectId, HitEffectMinScale);

        TryGainResource(attack, caster);

        if (target.Stats.Current.hp <= 0)
        {
            target.Die();
            return;
        }

        CalculateForces(attack, target, out float upperPowerX, out float knockBackX);

        if (!info.duplicate)
            attack.IgnoreTarget(col);

        if (TryStagger(caster, info, target))
            return;

        ApplyDeBuffs(caster, info, target, critical);

        // 피격 리액션보다 먼저 리스폰해 TrapRespawning 을 세워 둔다 (함정 피격 가이드 예외 처리용)
        TryRespawnPlayer(info, target);

        ApplyReaction(info, target, upperPowerX, knockBackX);
    }

    // 다른 진영의 투사체를 파괴한다 (보스 투사체 제외)
    private static bool TryDestroyProjectile(Character caster, Collider2D col)
    {
        if (!caster)
            return false;

        var projectile = col.GetComponent<IProjectile>();
        if (projectile == null)
            return false;

        if (projectile.OwnerFaction == Faction.None || projectile.OwnerFaction == caster.Faction || projectile.IsBoss)
            return false;

        projectile.Delete();
        return true;
    }

    // 함정: 플레이어·몬스터 / 플레이어 공격: 몬스터·NPC / 몬스터 공격: 플레이어·NPC
    private static bool IsEnemy(Character caster, Character target)
    {
        if (!caster)
            return target.Faction is Faction.Player or Faction.Monster;

        return caster.Faction switch
        {
            Faction.Player => target.Faction is Faction.Monster or Faction.Npc,
            Faction.Monster => target.Faction is Faction.Player or Faction.Npc,
            _ => true,
        };
    }

    private static bool IsHittable(Character target, AttackInfo info)
    {
        // 함정 리스폰 연출 중인 플레이어는 무적 무시 공격(함정 포함)도 통하지 않는다 — 함정 2회 피격 방지
        if (target is Player { TrapRespawning: true })
            return false;

        if ((target.Immortal || target.Dodge) && !info.ignoreImmortal)
            return false;

        return !target.IsDie && target.Stats.Current.hp > 0;
    }

    // 함정(respawnAttack)에 맞은 플레이어를 안전 위치로 되돌린다
    private static void TryRespawnPlayer(AttackInfo info, Character target)
    {
        if (info.respawnAttack && target is Player player)
            Services.Get<IPlayerPool>().RespawnAtMarker(player);
    }

    // 반격 자세의 대상이 정면에서 맞으면 반격 성공 (피해 없음)
    private static bool TryCounter(Attack attack, Character target)
    {
        if (target.Stats.Current.bodyType != EBodyType.Counter)
            return false;

        if (IsFromFront(attack, target))
        {
            target.MarkCounterHit();
            return true;
        }

        // 뒤에서 맞으면 반격이 풀린다
        target.Stats.ResetBodyType();
        return false;
    }

    private static bool IsFromFront(Attack attack, Character target)
    {
        bool targetFacesRight = target.FacingDir > 0;
        float attackX = attack.transform.position.x;
        float targetX = target.transform.position.x;

        // 근거리 고정 방향 공격은 공격 방향으로, 나머지는 판정 위치로 판단한다
        if (!attack.IsProjectile && attack.Info.directionType == EDirectionType.Fixed)
            return targetFacesRight ? attack.Dir == -1 : attack.Dir == 1;

        return targetFacesRight ? attackX > targetX : attackX < targetX;
    }

    private static bool RollCritical(Character caster, AttackInfo info)
    {
        if (!caster)
            return false;

        return Random.Range(0, 100) < caster.Stats.Current.criticalChance + info.criticalChance;
    }

    private static int ApplyDamage(Character caster, AttackInfo info, Character target, bool critical, bool isTrapAttack)
    {
        int damage;
        if (!caster)
        {
            // 시전자가 없으면(함정) 계수가 곧 피해량
            damage = info.coefficient;
        }
        else
        {
            float origin = caster.Stats.Current.power * info.coefficient * 0.01f;
            damage = critical ? (int)(origin * caster.Stats.Current.criticalDamage * 0.01f) : (int)origin;
        }

        damage = (int)(damage * Random.Range(DamageRandomMin, DamageRandomMax));

        int final = target.FinalDamage(damage);
        target.TakeDamage(final, isTrapAttack);
        target.ShowDamage(final, critical ? EDamageText.Critical : EDamageText.Normal);
        return final;
    }

    // 감전 상태면 준 피해의 10% 를 추가로 준다
    private static void ApplyShockBonus(Character target, int damage, bool critical)
    {
        if (!target.Buffs.Has(EBuffType.Shock))
            return;

        int bonus = target.FinalDamage((int)(damage * ShockBonusRate));
        target.TakeDamage(bonus, false);
        target.ShowDamage(bonus, EDamageText.Additional);
        target.SpawnHitEffect(CombatIds.ShockHitEffect);
    }

    private static void TryGainResource(Attack attack, Character caster)
    {
        if (attack.Info.gainResource <= 0)
            return;

        if (caster is Player player && attack.TryConsumeResourceGain())
            player.GainResource(attack.Info.gainResource);
    }

    private static void CalculateForces(Attack attack, Character target, out float upperPowerX, out float knockBackX)
    {
        var info = attack.Info;
        upperPowerX = info.upperPower.x;
        knockBackX = info.knockBack;

        switch (info.directionType)
        {
            // 시전자가 보는 쪽으로만 민다
            case EDirectionType.Fixed:
                upperPowerX = attack.Dir * Math.Abs(upperPowerX);
                knockBackX = attack.Dir * Math.Abs(knockBackX);
                break;

            // 판정 위치 기준으로 바깥쪽으로 민다
            case EDirectionType.Relative:
                bool targetOnLeft = attack.transform.position.x > target.transform.position.x;
                knockBackX = targetOnLeft ? -Math.Abs(knockBackX) : Math.Abs(knockBackX);
                float away = targetOnLeft ? -Math.Abs(upperPowerX) : Math.Abs(upperPowerX);
                upperPowerX = upperPowerX > 0 ? away : -away;
                break;
        }
    }

    // 무력화 게이지를 깎고, 다 깎이면 무력화. 무력화되면 true.
    private static bool TryStagger(Character caster, AttackInfo info, Character target)
    {
        if (!caster)
            return false;

        int stagger = (int)(info.stagger + info.stagger * caster.Stats.Current.staggerDamage * 0.01f);
        target.TakeStagger(stagger);

        bool breakable = target.Stats.Origin.bodyType is EBodyType.StrongArmor or EBodyType.HyperArmor;
        if (target.ImmuneStagger || target.Stats.Current.stagger > 0 || !breakable)
            return false;

        target.Stagger();
        return true;
    }

    private static void ApplyDeBuffs(Character caster, AttackInfo info, Character target, bool critical)
    {
        var originBody = target.Stats.Origin.bodyType;
        bool controllable = originBody is EBodyType.Normal or EBodyType.SuperArmor or EBodyType.HeavyArmor;

        foreach (var deBuff in info.deBuffInfoList)
        {
            if (Random.Range(0, 100) >= deBuff.deBuffPercent)
                continue;

            switch (deBuff.deBuff)
            {
                case EBuffType.Stun:
                    if (controllable)
                        target.Stun(deBuff.deBuffTime);
                    break;
                case EBuffType.ArmorBreak:
                    if (originBody == EBodyType.SuperArmor)
                        target.AddDeBuff(EBuffType.ArmorBreak, deBuff.deBuffTime, 0);
                    break;
                case EBuffType.Frozen:
                    if (controllable)
                        target.Frozen(deBuff.deBuffTime);
                    break;
                case EBuffType.Shock:
                    target.AddDeBuff(EBuffType.Shock, deBuff.deBuffTime, 0);
                    break;
                case EBuffType.Burn:
                    ApplyBurn(caster, info, target, deBuff.deBuffTime, critical);
                    break;
            }
        }
    }

    // 화상: 0.5초마다 시전자 공격력의 20% (함정은 계수를 공격력 대신 쓴다)
    private static void ApplyBurn(Character caster, AttackInfo info, Character target, float duration, bool critical)
    {
        int basePower = caster ? caster.Stats.Current.power : info.coefficient;

        void BurnTick()
        {
            int damage = (int)(basePower * BurnPowerRate);
            target.TakeDamage(damage, false);
            target.ShowDamage(damage, EDamageText.Dot);
            target.SpawnHitEffect(CombatIds.BurnHitEffect);

            if (target.Stats.Current.hp <= 0)
                target.Die();
        }

        target.AddDeBuff(EBuffType.Burn, duration, 0, null, BurnTickInterval, BurnTickInterval, BurnTick);
    }

    // 노멀, 또는 슈퍼아머 무시 공격에 맞은 슈퍼아머만 리액션을 받는다
    private static void ApplyReaction(AttackInfo info, Character target, float upperPowerX, float knockBackX)
    {
        var body = target.Stats.Current.bodyType;
        bool reactable = body == EBodyType.Normal || (body == EBodyType.SuperArmor && info.ignoreSuperArmor);
        if (!reactable)
            return;

        // 공중에 있으면 공격 종류와 무관하게 띄운다
        if (target.IsAirborne || target.IsInAir)
        {
            target.Airborne(upperPowerX, info.upperPower.y, false);
            return;
        }

        switch (info.effectType)
        {
            case EEffectType.Airborne:
                target.Airborne(upperPowerX, info.upperPower.y, false);
                break;
            case EEffectType.Damaged:
                target.Damaged(info.effectTime);
                target.KnockBack(knockBackX);
                break;
        }
    }
}
