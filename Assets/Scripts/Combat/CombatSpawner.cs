// 이펙트 · 공격 판정 · 투사체 소환
// 풀에서 꺼내고, 테이블 데이터에 따라 SpawnedObject / Attack / Missile 을 붙여 세팅한다.
// 한 id 가 여러 테이블에 있으면 모두 적용된다 (예: 이펙트이면서 공격 판정인 투사체).

using System;
using UnityEngine;

// 시전자가 직접 정리해야 하는 오브젝트의 종류
public enum ESpawnTrack
{
    None,          // 스스로 사라진다
    Normal,        // 유지 시간이 없는 이펙트 (행동이 끊기면 정리)
    Buff,          // 유지 시간이 없는 버프 이펙트 (버프가 끝나면 정리)
    ControlAttack, // 유지 시간이 없는 공격 판정 (행동이 끊기면 정리)
    Attack,        // 유지 시간이 있는 공격 판정
}

public struct SpawnOptions
{
    public bool withAttack;   // 공격 판정을 붙일지 (Attack.json 에 있을 때만)
    public bool isBuff;       // 버프 이펙트로 추적할지
    public int zAngle;        // 추가 회전 (시전자가 왼쪽을 보면 반대로)
    public int missileDir;    // 0 이면 시전자가 보는 방향
    public Transform follow;  // tracePos 인 오브젝트가 따라갈 대상
    public bool hasThrowTarget;   // 수류탄을 이 지점에 떨어지게 던진다
    public Vector2 throwTarget;

    public static SpawnOptions Attack(Transform follow = null) => new SpawnOptions { withAttack = true, follow = follow };
    public static SpawnOptions Effect(Transform follow = null) => new SpawnOptions { follow = follow };
}

public class CombatSpawner
{
    private readonly IObjectPool pool;
    private readonly GameTables tables;
    private readonly ISkillAttributeQuery attributes;
    private readonly ISoundPlayer sound;
    private readonly ICameraShaker shaker;
    private readonly HitResolver hitResolver;

    public CombatSpawner(IObjectPool pool, GameTables tables, ISkillAttributeQuery attributes,
                         ISoundPlayer sound, ICameraShaker shaker, HitResolver hitResolver)
    {
        this.pool = pool;
        this.tables = tables;
        this.attributes = attributes;
        this.sound = sound;
        this.shaker = shaker;
        this.hitResolver = hitResolver;
    }

    // caster 가 null 이면 함정 등 시전자 없는 소환. onTrack 으로 추적 대상을 알려준다.
    public GameObject Spawn(Character caster, string id, Vector3 position, SpawnOptions options,
                            Action<GameObject, ESpawnTrack> onTrack = null)
    {
        var obj = pool.Spawn(id, position);
        if (!obj)
            return null;

        float facing = caster ? caster.FacingDir : 1;
        var track = ESpawnTrack.None;

        var objectData = tables.GetSpawnedObject(id);
        SpawnedObject spawned = null;
        if (objectData != null)
        {
            spawned = GetOrAdd<SpawnedObject>(obj);
            spawned.Setup(objectData, facing);
            spawned.Activate(sound, shaker);
            spawned.ApplyAttributes(attributes);
            ApplyAngle(obj.transform, options.zAngle, facing);

            if (spawned.ObjectTime == 0)
                track = options.isBuff ? ESpawnTrack.Buff : ESpawnTrack.Normal;

            if (options.follow && spawned.TracePos)
                GetOrAdd<Trace>(obj).SetTarget(options.follow);
        }

        var attackData = options.withAttack ? tables.GetAttack(id) : null;
        if (attackData != null)
        {
            if (spawned)
                track = spawned.ObjectTime == 0 ? ESpawnTrack.ControlAttack : ESpawnTrack.Attack;

            var attack = GetOrAdd<Attack>(obj);
            attack.Setup(caster, attackData, attributes, hitResolver);
            attack.Activate();
        }

        var missileData = tables.GetMissile(id);
        if (missileData != null)
            SetupMissile(caster, obj, missileData, options.missileDir, facing, onTrack);

        var grenadeData = tables.GetGrenade(id);
        if (grenadeData != null)
            SetupGrenade(caster, obj, grenadeData, options, facing, onTrack);

        if (track != ESpawnTrack.None)
            onTrack?.Invoke(obj, track);

        return obj;
    }

    private void SetupMissile(Character caster, GameObject obj, MissileData data, int missileDir, float facing,
                              Action<GameObject, ESpawnTrack> onTrack)
    {
        var missile = GetOrAdd<Missile>(obj);
        var dir = missileDir == 0
            ? (facing < 0 ? Vector2.left : Vector2.right)
            : new Vector2(missileDir, 0);

        missile.Setup(data, dir,
            caster ? caster.Faction : Faction.None,
            caster && caster.IsBoss,
            (spawnId, at) => Spawn(caster, spawnId, at.position, SpawnOptions.Attack(at), onTrack),
            (effectId, at) => Spawn(caster, effectId, at, SpawnOptions.Effect()));
        missile.ApplyAttributes(attributes);
        missile.Launch();
    }

    private void SetupGrenade(Character caster, GameObject obj, GrenadeData data, SpawnOptions options, float facing,
                              Action<GameObject, ESpawnTrack> onTrack)
    {
        var grenade = GetOrAdd<Grenade>(obj);
        grenade.Setup(data, facing < 0 ? Vector2.left : Vector2.right,
            caster ? caster.Faction : Faction.None,
            caster && caster.IsBoss,
            (spawnId, at) => Spawn(caster, spawnId, at.position, SpawnOptions.Attack(at), onTrack),
            (effectId, at) => Spawn(caster, effectId, at, SpawnOptions.Effect()));

        if (options.hasThrowTarget)
            grenade.ThrowAt(options.throwTarget);
        else
            grenade.Throw();
    }

    // 시전자가 왼쪽을 보면 각도를 반대로 더한다
    private static void ApplyAngle(Transform target, int zAngle, float facing)
    {
        if (zAngle == 0)
            return;

        float angle = facing < 0 ? -zAngle : zAngle;
        var euler = target.eulerAngles;
        target.eulerAngles = new Vector3(euler.x, euler.y, euler.z + angle);
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        var component = obj.GetComponent<T>();
        return component ? component : obj.AddComponent<T>();
    }
}
